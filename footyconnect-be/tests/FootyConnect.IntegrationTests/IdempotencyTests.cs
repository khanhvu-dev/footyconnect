using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FootyConnect.Application.Common.Results;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;
using FootyConnect.IntegrationTests.Infrastructure;
using FootyConnect.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FootyConnect.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class IdempotencyTests(SqlServerFixture sqlServerFixture) : IAsyncLifetime
{
    private ApiFactory _factory = null!;

    public async Task InitializeAsync()
    {
        _factory = new ApiFactory(sqlServerFixture.ConnectionString);
        await DatabaseReset.MigrateAndClearAsync(_factory.Services);
    }

    public Task DisposeAsync()
    {
        _factory.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task RepeatedPostWithSameKeyAndRequest_ReplaysOriginalResponseWithoutRunningAgain()
    {
        TestData data = await SeedAsync();
        DateTime startUtc = FutureStartUtc();
        object payload = CreatePayload(data, startUtc, "Idempotent request");
        string key = $"create-{Guid.NewGuid():N}";
        using HttpClient client = _factory.CreateClientFor(data.ManagerA.Id);

        HttpResponseMessage firstResponse = await client.PostJsonWithKeyAsync(
            "/api/v2/match-requests",
            payload,
            key);
        string firstBody = await firstResponse.Content.ReadAsStringAsync();
        Assert.True(firstResponse.StatusCode == HttpStatusCode.Created, firstBody);
        Assert.False(firstResponse.Headers.Contains("Idempotent-Replay"));

        HttpResponseMessage replayResponse = await client.PostJsonWithKeyAsync(
            "/api/v2/match-requests",
            payload,
            key);
        string replayBody = await replayResponse.Content.ReadAsStringAsync();
        Assert.True(replayResponse.StatusCode == HttpStatusCode.Created, replayBody);
        Assert.True(replayResponse.Headers.TryGetValues("Idempotent-Replay", out IEnumerable<string>? replayValues));
        Assert.Equal("true", Assert.Single(replayValues));
        Assert.Equal(firstBody, replayBody);
        Assert.Equal(firstResponse.Content.Headers.ContentType?.ToString(), replayResponse.Content.Headers.ContentType?.ToString());

        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        Assert.Equal(1, await dbContext.MatchRequests.CountAsync());
        IdempotencyRecord stored = await dbContext.IdempotencyRecords.AsNoTracking().SingleAsync();
        Assert.Equal(data.ManagerA.Id, stored.UserId);
        Assert.Equal(key, stored.Key);
        Assert.Equal("POST", stored.Method);
        Assert.Equal("/api/v2/match-requests", stored.Path);
        Assert.Equal(64, stored.RequestHash.Length);
        Assert.Equal(201, stored.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(stored.ContentType));
        Assert.True(stored.ExpiresAtUtc > DateTime.UtcNow.AddHours(23));
    }

    [Fact]
    public async Task ReusingKeyForDifferentRequest_ReturnsConflictWithoutRunningOperation()
    {
        TestData data = await SeedAsync();
        DateTime startUtc = FutureStartUtc();
        string key = $"conflict-{Guid.NewGuid():N}";
        using HttpClient client = _factory.CreateClientFor(data.ManagerA.Id);

        HttpResponseMessage firstResponse = await client.PostJsonWithKeyAsync(
            "/api/v2/match-requests",
            CreatePayload(data, startUtc, "First request"),
            key);
        string firstBody = await firstResponse.Content.ReadAsStringAsync();
        Assert.True(firstResponse.StatusCode == HttpStatusCode.Created, firstBody);

        HttpResponseMessage conflictResponse = await client.PostJsonWithKeyAsync(
            "/api/v2/match-requests",
            CreatePayload(data, startUtc.AddHours(3), "Different request"),
            key);
        string conflictBody = await conflictResponse.Content.ReadAsStringAsync();
        Assert.True(conflictResponse.StatusCode == HttpStatusCode.Conflict, conflictBody);
        Assert.False(conflictResponse.Headers.Contains("Idempotent-Replay"));
        using JsonDocument conflictDocument = JsonDocument.Parse(conflictBody);
        Assert.False(conflictDocument.RootElement.GetProperty("isSuccess").GetBoolean());
        Assert.Equal(
            nameof(ErrorType.ConflictError),
            conflictDocument.RootElement.GetProperty("error").GetProperty("code").GetString());

        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        Assert.Equal(1, await dbContext.MatchRequests.CountAsync());
        Assert.Equal(1, await dbContext.IdempotencyRecords.CountAsync());
    }

    [Fact]
    public async Task MissingOrInvalidKey_IsRejectedBeforeChangingData()
    {
        TestData data = await SeedAsync();
        DateTime startUtc = FutureStartUtc();
        using HttpClient client = _factory.CreateClientFor(data.ManagerA.Id);

        using var missingKeyRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v2/match-requests")
        {
            Content = JsonContent.Create(CreatePayload(data, startUtc, "Missing key"))
        };
        HttpResponseMessage missingKeyResponse = await client.SendAsync(missingKeyRequest);
        string missingKeyBody = await missingKeyResponse.Content.ReadAsStringAsync();
        Assert.True(missingKeyResponse.StatusCode == HttpStatusCode.BadRequest, missingKeyBody);
        using JsonDocument missingKeyDocument = JsonDocument.Parse(missingKeyBody);
        Assert.False(missingKeyDocument.RootElement.GetProperty("isSuccess").GetBoolean());
        Assert.Equal(
            nameof(ErrorType.ValidationError),
            missingKeyDocument.RootElement.GetProperty("error").GetProperty("code").GetString());

        using var longKeyRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v2/match-requests")
        {
            Content = JsonContent.Create(CreatePayload(data, startUtc.AddHours(2), "Long key"))
        };
        longKeyRequest.Headers.TryAddWithoutValidation("Idempotency-Key", new string('k', 129));
        HttpResponseMessage longKeyResponse = await client.SendAsync(longKeyRequest);
        string longKeyBody = await longKeyResponse.Content.ReadAsStringAsync();
        Assert.True(longKeyResponse.StatusCode == HttpStatusCode.BadRequest, longKeyBody);

        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        Assert.Equal(0, await dbContext.MatchRequests.CountAsync());
        Assert.Equal(0, await dbContext.IdempotencyRecords.CountAsync());
    }

    [Fact]
    public async Task ConcurrentPostsWithSameKey_SerializeAndReplaySingleOperation()
    {
        TestData data = await SeedAsync();
        DateTime startUtc = FutureStartUtc();
        object payload = CreatePayload(data, startUtc, "Concurrent request");
        string json = JsonSerializer.Serialize(payload);
        string key = $"concurrent-{Guid.NewGuid():N}";
        using HttpClient client = _factory.CreateClientFor(data.ManagerA.Id);

        Task<HttpResponseMessage> SendAsync()
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/api/v2/match-requests")
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
            request.Headers.Add("Idempotency-Key", key);
            return client.SendAsync(request);
        }

        HttpResponseMessage[] responses = await Task.WhenAll(
            Enumerable.Range(0, 5).Select(_ => SendAsync()));
        string[] bodies = await Task.WhenAll(responses.Select(response => response.Content.ReadAsStringAsync()));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Created, response.StatusCode));
        Assert.All(bodies, body => Assert.Equal(bodies[0], body));
        Assert.Equal(
            1,
            responses.Count(response => !response.Headers.Contains("Idempotent-Replay")));
        Assert.Equal(
            4,
            responses.Count(response => response.Headers.TryGetValues("Idempotent-Replay", out IEnumerable<string>? values)
                && values.Single() == "true"));

        using JsonDocument document = JsonDocument.Parse(bodies[0]);
        Guid requestId = document.RootElement.GetProperty("value").GetProperty("id").GetGuid();
        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        MatchRequest stored = await dbContext.MatchRequests.SingleAsync();
        Assert.Equal(requestId, stored.Id);
        Assert.Equal(1, await dbContext.IdempotencyRecords.CountAsync());
    }

    [Fact]
    public async Task ExpiredKey_IsRemovedOnReadAndCanBeReused()
    {
        TestData data = await SeedAsync();
        DateTime startUtc = FutureStartUtc();
        string key = $"expired-{Guid.NewGuid():N}";
        await SeedAsync(dbContext => dbContext.IdempotencyRecords.Add(new IdempotencyRecord
        {
            Id = Guid.NewGuid(),
            UserId = data.ManagerA.Id,
            Key = key,
            Method = "POST",
            Path = "/api/v2/match-requests",
            RequestHash = new string('0', 64),
            StatusCode = 201,
            ContentType = "application/json; charset=utf-8",
            ResponseBody = "{\"isSuccess\":true,\"value\":{\"id\":\"00000000-0000-0000-0000-000000000000\"}}",
            CreatedAtUtc = DateTime.UtcNow.AddHours(-25),
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1)
        }));

        using HttpClient client = _factory.CreateClientFor(data.ManagerA.Id);
        HttpResponseMessage response = await client.PostJsonWithKeyAsync(
            "/api/v2/match-requests",
            CreatePayload(data, startUtc, "After expiry"),
            key);
        string body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, body);
        Assert.False(response.Headers.Contains("Idempotent-Replay"));

        using JsonDocument document = JsonDocument.Parse(body);
        Guid requestId = document.RootElement.GetProperty("value").GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, requestId);

        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        Assert.Equal(1, await dbContext.MatchRequests.CountAsync());
        IdempotencyRecord stored = await dbContext.IdempotencyRecords.AsNoTracking().SingleAsync();
        Assert.Equal(key, stored.Key);
        Assert.True(stored.ExpiresAtUtc > DateTime.UtcNow);
    }

    private async Task<TestData> SeedAsync()
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        TestData data = await TestData.SeedAsync(dbContext);
        Team teamB = await dbContext.Teams.SingleAsync(team => team.Id == data.TeamB.Id);
        teamB.MatchFormat = MatchFormat.FiveASide;
        await dbContext.SaveChangesAsync(CancellationToken.None);
        return data;
    }

    private async Task SeedAsync(Action<FootyConnectDbContext> seed)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        seed(dbContext);
        await dbContext.SaveChangesAsync(CancellationToken.None);
    }

    private static object CreatePayload(TestData data, DateTime startUtc, string message)
    {
        return new
        {
            requestingTeamId = data.TeamA.Id,
            opponentTeamId = data.TeamB.Id,
            proposedStartUtc = startUtc,
            proposedEndUtc = startUtc.AddHours(1),
            matchFormat = MatchFormat.FiveASide,
            message
        };
    }

    private static DateTime FutureStartUtc()
    {
        DateTime now = DateTime.UtcNow;
        return new DateTime(now.Year, now.Month, now.Day, 18, 0, 0, DateTimeKind.Utc).AddDays(3);
    }
}

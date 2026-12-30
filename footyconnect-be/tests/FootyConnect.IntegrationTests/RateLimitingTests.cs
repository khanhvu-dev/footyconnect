using System.Net;
using System.Net.Http;
using System.Text.Json;
using FootyConnect.Application.Common.Results;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;
using FootyConnect.Infrastructure.ConfigurationOptions;
using FootyConnect.IntegrationTests.Infrastructure;
using FootyConnect.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FootyConnect.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class RateLimitingTests(SqlServerFixture sqlServerFixture) : IAsyncLifetime
{
    private ApiFactory _factory = null!;

    public async Task InitializeAsync()
    {
        _factory = new ApiFactory(
            sqlServerFixture.ConnectionString,
            new RateLimitingOptions
            {
                WindowSeconds = 60,
                ReadPermitLimit = 2,
                WritePermitLimit = 1
            });
        await DatabaseReset.MigrateAndClearAsync(_factory.Services);
    }

    public Task DisposeAsync()
    {
        _factory.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task ReadLimit_Exceeded_Returns429WithRetryAfterAndResultEnvelope()
    {
        TestData data = await SeedAsync();
        using HttpClient client = _factory.CreateClientFor(data.SquadMemberA1.Id);

        for (int requestNumber = 1; requestNumber <= 2; requestNumber++)
        {
            HttpResponseMessage allowedResponse = await client.GetAsync("/api/v2/discovery/teams");
            string allowedBody = await allowedResponse.Content.ReadAsStringAsync();
            Assert.True(allowedResponse.StatusCode == HttpStatusCode.OK, allowedBody);
        }

        HttpResponseMessage limitedResponse = await client.GetAsync("/api/v2/discovery/teams");
        string limitedBody = await limitedResponse.Content.ReadAsStringAsync();
        Assert.True(limitedResponse.StatusCode == HttpStatusCode.TooManyRequests, limitedBody);
        AssertRetryAfter(limitedResponse);
        AssertErrorEnvelope(limitedBody, ErrorType.TooManyRequestsError);
    }

    [Fact]
    public async Task WriteLimit_Exceeded_Returns429WithoutRunningOperationAndIsPartitionedByUser()
    {
        TestData data = await SeedAsync();
        DateTime startUtc = FutureStartUtc();
        using HttpClient managerAClient = _factory.CreateClientFor(data.ManagerA.Id);
        using HttpClient managerBClient = _factory.CreateClientFor(data.ManagerB.Id);

        HttpResponseMessage firstResponse = await managerAClient.PostJsonWithKeyAsync(
            "/api/v2/match-requests",
            CreatePayload(data.TeamA.Id, data.TeamB.Id, startUtc, "First request"));
        string firstBody = await firstResponse.Content.ReadAsStringAsync();
        Assert.True(firstResponse.StatusCode == HttpStatusCode.Created, firstBody);

        HttpResponseMessage limitedResponse = await managerAClient.PostJsonWithKeyAsync(
            "/api/v2/match-requests",
            CreatePayload(data.TeamA.Id, data.TeamB.Id, startUtc.AddHours(3), "Second request"));
        string limitedBody = await limitedResponse.Content.ReadAsStringAsync();
        Assert.True(limitedResponse.StatusCode == HttpStatusCode.TooManyRequests, limitedBody);
        AssertRetryAfter(limitedResponse);
        AssertErrorEnvelope(limitedBody, ErrorType.TooManyRequestsError);

        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
            Assert.Equal(1, await dbContext.MatchRequests.CountAsync());
            Assert.Equal(1, await dbContext.IdempotencyRecords.CountAsync());
        }

        HttpResponseMessage otherUserResponse = await managerBClient.PostJsonWithKeyAsync(
            "/api/v2/match-requests",
            CreatePayload(data.TeamB.Id, data.TeamA.Id, startUtc.AddHours(6), "Other user request"));
        string otherUserBody = await otherUserResponse.Content.ReadAsStringAsync();
        Assert.True(otherUserResponse.StatusCode == HttpStatusCode.Created, otherUserBody);

        using IServiceScope verificationScope = _factory.Services.CreateScope();
        FootyConnectDbContext verificationContext =
            verificationScope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        Assert.Equal(2, await verificationContext.MatchRequests.CountAsync());
        Assert.Equal(2, await verificationContext.IdempotencyRecords.CountAsync());
    }

    private static void AssertRetryAfter(HttpResponseMessage response)
    {
        Assert.True(response.Headers.TryGetValues("Retry-After", out IEnumerable<string>? values));
        string retryAfter = Assert.Single(values);
        Assert.True(int.TryParse(retryAfter, out int seconds), $"Retry-After was '{retryAfter}'.");
        Assert.InRange(seconds, 1, 60);
    }

    private static void AssertErrorEnvelope(string body, ErrorType expectedError)
    {
        using JsonDocument document = JsonDocument.Parse(body);
        JsonElement root = document.RootElement;
        Assert.False(root.GetProperty("isSuccess").GetBoolean());
        Assert.True(root.GetProperty("isFailure").GetBoolean());
        Assert.Equal(
            expectedError.ToString(),
            root.GetProperty("error").GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("error").GetProperty("message").GetString()));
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

    private static object CreatePayload(
        Guid requestingTeamId,
        Guid opponentTeamId,
        DateTime startUtc,
        string message)
    {
        return new
        {
            requestingTeamId,
            opponentTeamId,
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

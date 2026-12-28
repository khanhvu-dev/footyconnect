using System.Net;
using System.Net.Http;
using System.Text.Json;
using FootyConnect.Domain.Enums;
using FootyConnect.IntegrationTests.Infrastructure;
using FootyConnect.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace FootyConnect.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class VersioningTests(SqlServerFixture sqlServerFixture) : IAsyncLifetime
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
    public async Task DiscoveryV2Endpoint_ReturnsLinkedPageForSignedInCaller()
    {
        TestData data = await SeedAsync();
        using HttpClient client = _factory.CreateClientFor(data.SquadMemberA1.Id);

        HttpResponseMessage response = await client.GetAsync("/api/v2/discovery/teams?pageSize=1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.TryGetValues("api-supported-versions", out IEnumerable<string>? versions));
        Assert.Contains("2.0", versions);

        using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        JsonElement root = document.RootElement;
        Assert.True(root.GetProperty("isSuccess").GetBoolean());
        JsonElement page = root.GetProperty("value");
        Assert.Equal(2, page.GetProperty("total").GetInt32());
        Assert.Equal(1, page.GetProperty("page").GetInt32());
        Assert.Equal(1, page.GetProperty("pageSize").GetInt32());
        string nextHref = page.GetProperty("_links").GetProperty("next").GetProperty("href").GetString()!;
        Assert.StartsWith("/api/v2/discovery/teams?", nextHref);
        Assert.Contains("page=2", nextHref);

        JsonElement item = Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.Equal(data.TeamA.Id, item.GetProperty("id").GetGuid());
        Assert.Equal("Alpha FC", item.GetProperty("name").GetString());
        Assert.Equal("Manager A", item.GetProperty("managerName").GetString());
        Assert.Equal((int)MatchFormat.FiveASide, item.GetProperty("matchFormat").GetInt32());
        Assert.Equal((int)SkillLevel.Intermediate, item.GetProperty("skillLevel").GetInt32());
        Assert.Equal(2, item.GetProperty("memberCount").GetInt32());
        Assert.Equal(JsonValueKind.Null, item.GetProperty("isBusy").ValueKind);

        JsonElement links = item.GetProperty("_links");
        JsonElement teamLink = Assert.Single(links.EnumerateObject()).Value;
        Assert.Equal($"/api/v2/teams/{data.TeamA.Id}", teamLink.GetProperty("href").GetString());
        Assert.Equal("GET", teamLink.GetProperty("method").GetString());

        JsonElement collectionLinks = page.GetProperty("_links");
        Assert.StartsWith("/api/v2/discovery/teams?", collectionLinks.GetProperty("self").GetProperty("href").GetString());
        Assert.True(collectionLinks.TryGetProperty("prev", out _) == false);
    }

    [Fact]
    public async Task DiscoveryV2Endpoint_RequiresAuthenticationAndValidatesQuery()
    {
        using HttpClient anonymous = _factory.CreateAnonymousClient();
        HttpResponseMessage anonymousResponse = await anonymous.GetAsync("/api/v2/discovery/teams");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);

        TestData data = await SeedAsync();
        using HttpClient client = _factory.CreateClientFor(data.SquadMemberA1.Id);
        HttpResponseMessage invalidResponse = await client.GetAsync(
            $"/api/v2/discovery/teams?busyFromUtc={Uri.EscapeDataString("2026-12-28T12:00:00Z")}");
        Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);
    }

    [Fact]
    public async Task ExistingUnversionedRoutes_StillWork()
    {
        TestData data = await SeedAsync();
        using HttpClient client = _factory.CreateClientFor(data.ManagerA.Id);

        HttpResponseMessage response = await client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains(data.ManagerA.Email, body);
    }

    [Fact]
    public async Task UnsupportedApiVersion_IsRejected()
    {
        using HttpClient client = _factory.CreateAnonymousClient();

        HttpResponseMessage discoveryResponse = await client.GetAsync("/api/v3/discovery/teams");

        Assert.Equal(HttpStatusCode.BadRequest, discoveryResponse.StatusCode);
    }

    [Fact]
    public async Task OpenApiDocuments_AreServedPerVersion()
    {
        using HttpClient client = _factory.CreateAnonymousClient();

        HttpResponseMessage v2Response = await client.GetAsync("/openapi/v2.json");
        string v2Body = await v2Response.Content.ReadAsStringAsync();
        Assert.True(v2Response.StatusCode == HttpStatusCode.OK, $"v2 status: {(int)v2Response.StatusCode} {v2Body}");
        using JsonDocument v2 = JsonDocument.Parse(v2Body);
        Assert.True(v2.RootElement.GetProperty("paths").TryGetProperty("/api/v2/discovery/teams", out _), v2Body);
        Assert.True(v2.RootElement.GetProperty("components").GetProperty("securitySchemes").TryGetProperty("Bearer", out _));

        HttpResponseMessage v1Response = await client.GetAsync("/openapi/v1.json");
        string v1Body = await v1Response.Content.ReadAsStringAsync();
        Assert.True(v1Response.StatusCode == HttpStatusCode.OK, $"v1 status: {(int)v1Response.StatusCode} {v1Body}");
        using JsonDocument v1 = JsonDocument.Parse(v1Body);
        Assert.True(v1.RootElement.GetProperty("paths").TryGetProperty("/api/users/me", out _), v1Body);
        Assert.True(v1.RootElement.GetProperty("paths").TryGetProperty("/api/football-pitches", out _), v1Body);
        Assert.False(v1.RootElement.GetProperty("paths").TryGetProperty("/api/v2/discovery/teams", out _), v1Body);
        Assert.True(v1.RootElement.GetProperty("components").GetProperty("securitySchemes").TryGetProperty("Bearer", out _));
    }

    private async Task<TestData> SeedAsync()
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        FootyConnectDbContext dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
        return await TestData.SeedAsync(dbContext);
    }
}

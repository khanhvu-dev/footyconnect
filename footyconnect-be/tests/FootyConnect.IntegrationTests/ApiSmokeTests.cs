using FootyConnect.IntegrationTests.Infrastructure;
using FootyConnect.Persistence;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http;
using Xunit;

namespace FootyConnect.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class ApiSmokeTests(SqlServerFixture sqlServerFixture) : IAsyncLifetime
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
    public async Task AuthenticatedRequest_ReturnsSeededUser()
    {
        TestData data;
        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
            data = await TestData.SeedAsync(dbContext);
        }

        using HttpClient client = _factory.CreateClientFor(data.ManagerA.Id);

        HttpResponseMessage response = await client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains(data.ManagerA.Email, body);
    }

    [Fact]
    public async Task AnonymousRequest_IsRejected()
    {
        using HttpClient client = _factory.CreateAnonymousClient();

        HttpResponseMessage response = await client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}

using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using FootyConnect.IntegrationTests.Infrastructure;

namespace FootyConnect.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class ContractTests(SqlServerFixture sqlServerFixture) : IAsyncLifetime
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
    public async Task V2OpenApiContract_MatchesCommittedSnapshot()
    {
        using HttpClient client = _factory.CreateAnonymousClient();
        HttpResponseMessage response = await client.GetAsync("/openapi/v2.json");
        string body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"status: {(int)response.StatusCode} {body}");

        string normalized = NormalizeJson(body);
        string contractPath = FindContractPath();

        if (Environment.GetEnvironmentVariable("UPDATE_CONTRACTS") == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(contractPath)!);
            await File.WriteAllTextAsync(contractPath, normalized, new UTF8Encoding(false));
            return;
        }

        Assert.True(
            File.Exists(contractPath),
            $"Contract snapshot missing at {contractPath}. Run tests with UPDATE_CONTRACTS=1 to generate it.");
        string expected = NormalizeJson(await File.ReadAllTextAsync(contractPath));
        Assert.Equal(expected, normalized);
    }

    private static string FindContractPath()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string testProjectDirectory = Path.Combine(
                directory.FullName,
                "footyconnect-be",
                "tests",
                "FootyConnect.IntegrationTests");
            if (Directory.Exists(testProjectDirectory))
            {
                return Path.Combine(testProjectDirectory, "Contracts", "openapi.v2.json");
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate the integration test project directory.");
    }

    private static string NormalizeJson(string json)
    {
        JsonNode node = JsonNode.Parse(json)
            ?? throw new InvalidOperationException("OpenAPI document was empty.");
        if (node is not JsonObject root)
        {
            throw new InvalidOperationException("OpenAPI document root must be an object.");
        }

        // The generated title and server URL depend on the hosting environment.
        root.Remove("servers");
        if (root["info"] is JsonObject info)
        {
            info["title"] = "FootyConnect | v2";
        }

        JsonNode sorted = SortNode(root);
        string normalized = sorted.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        return normalized.Replace("\r\n", "\n", StringComparison.Ordinal) + "\n";
    }

    private static JsonNode SortNode(JsonNode node)
    {
        return node switch
        {
            JsonObject jsonObject => SortObject(jsonObject),
            JsonArray jsonArray => SortArray(jsonArray),
            _ => node.DeepClone()
        };
    }

    private static JsonObject SortObject(JsonObject source)
    {
        var sorted = new JsonObject();
        foreach (KeyValuePair<string, JsonNode?> property in source.OrderBy(
            property => property.Key,
            StringComparer.Ordinal))
        {
            sorted[property.Key] = property.Value is null ? null : SortNode(property.Value);
        }

        return sorted;
    }

    private static JsonArray SortArray(JsonArray source)
    {
        var sorted = new JsonArray();
        foreach (JsonNode? item in source)
        {
            sorted.Add(item is null ? null : SortNode(item));
        }

        return sorted;
    }
}

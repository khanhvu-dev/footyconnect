using FootyConnect.Application.Common;
using FootyConnect.Infrastructure.ConfigurationOptions;
using FootyConnect.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FootyConnect.IntegrationTests.Infrastructure;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private const string TestJwtSecretKey = "integration-tests-signing-key-0123456789";

    private readonly string _connectionString;
    private readonly Dictionary<string, string?> _configurationOverrides = [];

    public ApiFactory(
        string connectionString,
        RateLimitingOptions? rateLimitingOptions = null,
        IDictionary<string, string?>? configurationOverrides = null)
    {
        _connectionString = connectionString;

        _configurationOverrides["ConnectionStrings:FootyConnectDb"] = connectionString;
        _configurationOverrides["JwtOptions:SecretKey"] = TestJwtSecretKey;
        _configurationOverrides["Admin:Email"] = string.Empty;
        _configurationOverrides["Admin:InitialPassword"] = string.Empty;

        if (rateLimitingOptions is not null)
        {
            _configurationOverrides["RateLimiting:WindowSeconds"] = rateLimitingOptions.WindowSeconds.ToString();
            _configurationOverrides["RateLimiting:ReadPermitLimit"] = rateLimitingOptions.ReadPermitLimit.ToString();
            _configurationOverrides["RateLimiting:WritePermitLimit"] = rateLimitingOptions.WritePermitLimit.ToString();
        }

        if (configurationOverrides is not null)
        {
            foreach (var (key, value) in configurationOverrides)
            {
                _configurationOverrides[key] = value;
            }
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(_configurationOverrides);
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<FootyConnectDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll<IDbContextOptionsConfiguration<FootyConnectDbContext>>();
            services.AddDbContext<FootyConnectDbContext>(options =>
                options.UseSqlServer(_connectionString, sql =>
                {
                    sql.EnableRetryOnFailure(5, TimeSpan.FromMilliseconds(200), null);
                    sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SingleQuery);
                }));

            services.AddAuthentication(options =>
            {
                options.DefaultScheme = TestAuthDefaults.Scheme;
                options.DefaultAuthenticateScheme = TestAuthDefaults.Scheme;
                options.DefaultChallengeScheme = TestAuthDefaults.Scheme;
                options.DefaultForbidScheme = TestAuthDefaults.Scheme;
            }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                TestAuthDefaults.Scheme,
                _ => { });
        });
    }

    public HttpClient CreateClientFor(Guid userId, string role = Roles.NormalUser)
    {
        HttpClient client = CreateClient();
        client.DefaultRequestHeaders.Remove(TestAuthDefaults.UserIdHeader);
        client.DefaultRequestHeaders.Remove(TestAuthDefaults.RoleHeader);
        client.DefaultRequestHeaders.Add(TestAuthDefaults.UserIdHeader, userId.ToString());
        client.DefaultRequestHeaders.Add(TestAuthDefaults.RoleHeader, role);
        return client;
    }

    public HttpClient CreateAnonymousClient() => CreateClient();
}

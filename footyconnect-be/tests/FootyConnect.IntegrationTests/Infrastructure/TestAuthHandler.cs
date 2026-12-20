using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace FootyConnect.IntegrationTests.Infrastructure;

public static class TestAuthDefaults
{
    public const string Scheme = "Test";
    public const string UserIdHeader = "X-Test-User-Id";
    public const string RoleHeader = "X-Test-Role";
}

public sealed class TestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(TestAuthDefaults.UserIdHeader, out var userIdValues))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        string? userId = userIdValues.FirstOrDefault();
        if (!Guid.TryParse(userId, out Guid parsedUserId))
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid test user id header."));
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, parsedUserId.ToString()),
            new("sub", parsedUserId.ToString())
        };

        if (Request.Headers.TryGetValue(TestAuthDefaults.RoleHeader, out var roleValues))
        {
            foreach (string role in roleValues
                .ToString()
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }
        }

        var identity = new ClaimsIdentity(claims, TestAuthDefaults.Scheme);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, TestAuthDefaults.Scheme);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

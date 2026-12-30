using System.Text;
using FootyConnect.Application.Common.Idempotency;

namespace FootyConnect.UnitTests;

public sealed class IdempotencyRequestHashTests
{
    [Fact]
    public void Compute_IsDeterministicLowercaseHexSha256()
    {
        byte[] body = Encoding.UTF8.GetBytes("{\"message\":\"hello\"}");

        string first = IdempotencyRequestHash.Compute("POST", "/api/v2/match-requests", body);
        string second = IdempotencyRequestHash.Compute("POST", "/api/v2/match-requests", body);

        Assert.Equal(first, second);
        Assert.Equal(64, first.Length);
        Assert.Equal(first.ToLowerInvariant(), first);
        Assert.True(first.All(character => Uri.IsHexDigit(character)));
    }

    [Fact]
    public void Compute_ChangesWithBodyMethodAndPath()
    {
        byte[] body = Encoding.UTF8.GetBytes("{\"message\":\"hello\"}");
        string baseline = IdempotencyRequestHash.Compute("POST", "/api/v2/match-requests", body);

        Assert.NotEqual(
            baseline,
            IdempotencyRequestHash.Compute("POST", "/api/v2/match-requests", Encoding.UTF8.GetBytes("{\"message\":\"other\"}")));
        Assert.NotEqual(
            baseline,
            IdempotencyRequestHash.Compute("PUT", "/api/v2/match-requests", body));
        Assert.NotEqual(
            baseline,
            IdempotencyRequestHash.Compute("POST", "/api/v2/matches/123/cancel", body));
        Assert.NotEqual(
            baseline,
            IdempotencyRequestHash.Compute("POST", "/api/v2/match-requests", []));
    }
}

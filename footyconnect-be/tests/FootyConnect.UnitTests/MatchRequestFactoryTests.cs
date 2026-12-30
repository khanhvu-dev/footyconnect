using FootyConnect.Application.Abstractions;
using FootyConnect.Application.MatchRequests;
using FootyConnect.CrossCuttingConcerns.DateTimes;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;

namespace FootyConnect.UnitTests;

public sealed class MatchRequestFactoryTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 28, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid RequestingTeamId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OpponentTeamId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid RequesterId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    [Fact]
    public void Create_SetsPendingRequestFieldsAndUsesFixedClock()
    {
        var factory = new MatchRequestFactory(new FixedDateTimeProvider(NowUtc), new MatchRequestSettings());
        DateTime startUtc = NowUtc.AddDays(5);
        DateTime endUtc = startUtc.AddHours(1);

        MatchRequest request = factory.Create(
            RequestingTeamId,
            OpponentTeamId,
            startUtc,
            endUtc,
            MatchFormat.FiveASide,
            "Evening match",
            RequesterId);

        Assert.NotEqual(Guid.Empty, request.Id);
        Assert.Equal(RequestingTeamId, request.RequestingTeamId);
        Assert.Equal(OpponentTeamId, request.OpponentTeamId);
        Assert.Equal(startUtc, request.ProposedStartUtc);
        Assert.Equal(endUtc, request.ProposedEndUtc);
        Assert.Equal(MatchFormat.FiveASide, request.MatchFormat);
        Assert.Equal("Evening match", request.Message);
        Assert.Equal(MatchRequestStatus.Pending, request.Status);
        Assert.Equal(RequesterId, request.RequestedByUserId);
        Assert.Equal(NowUtc, request.CreatedAtUtc);
        Assert.Null(request.RespondedAtUtc);
        Assert.Null(request.RespondedByUserId);
    }

    [Fact]
    public void Create_UsesThreeDayWindowWhenItIsEarlierThanStartLeadTime()
    {
        var factory = new MatchRequestFactory(new FixedDateTimeProvider(NowUtc), new MatchRequestSettings());
        DateTime startUtc = NowUtc.AddDays(5);

        MatchRequest request = factory.Create(
            RequestingTeamId,
            OpponentTeamId,
            startUtc,
            startUtc.AddHours(1),
            MatchFormat.FiveASide,
            null,
            RequesterId);

        Assert.Equal(NowUtc.AddDays(3), request.ExpiresAtUtc);
    }

    [Fact]
    public void Create_UsesTwentyFourHoursBeforeStartWhenItIsEarlierThanThreeDayWindow()
    {
        var factory = new MatchRequestFactory(new FixedDateTimeProvider(NowUtc), new MatchRequestSettings());
        DateTime startUtc = NowUtc.AddDays(2);

        MatchRequest request = factory.Create(
            RequestingTeamId,
            OpponentTeamId,
            startUtc,
            startUtc.AddHours(1),
            MatchFormat.FiveASide,
            null,
            RequesterId);

        Assert.Equal(startUtc.AddHours(-24), request.ExpiresAtUtc);
        Assert.Equal(NowUtc.AddDays(1), request.ExpiresAtUtc);
    }

    [Theory]
    [InlineData(4, 0, 72)]
    [InlineData(10, 0, 72)]
    [InlineData(1, 1, 1)]
    [InlineData(2, 0, 24)]
    public void Create_ComputesEarlierOfThreeDaysAndStartMinusTwentyFourHours(
        int startDays,
        int startHours,
        int expectedExpiryHours)
    {
        var factory = new MatchRequestFactory(new FixedDateTimeProvider(NowUtc), new MatchRequestSettings());
        DateTime startUtc = NowUtc.AddDays(startDays).AddHours(startHours);

        MatchRequest request = factory.Create(
            RequestingTeamId,
            OpponentTeamId,
            startUtc,
            startUtc.AddHours(1),
            MatchFormat.FiveASide,
            null,
            RequesterId);

        Assert.Equal(NowUtc.AddHours(expectedExpiryHours), request.ExpiresAtUtc);
    }

    [Fact]
    public void Expiry_ReportsOnlyPendingRequestsPastExpiryAsExpired()
    {
        DateTime expiresAtUtc = NowUtc.AddHours(1);
        MatchRequest pending = NewRequest(MatchRequestStatus.Pending, expiresAtUtc);
        MatchRequest accepted = NewRequest(MatchRequestStatus.Accepted, expiresAtUtc);
        MatchRequest declined = NewRequest(MatchRequestStatus.Declined, expiresAtUtc);

        Assert.False(MatchRequestExpiry.IsExpired(pending, NowUtc));
        Assert.Equal(MatchRequestStatus.Pending, MatchRequestExpiry.GetEffectiveStatus(pending, NowUtc));

        DateTime atExpiryUtc = expiresAtUtc;
        Assert.True(MatchRequestExpiry.IsExpired(pending, atExpiryUtc));
        Assert.Equal(MatchRequestStatus.Expired, MatchRequestExpiry.GetEffectiveStatus(pending, atExpiryUtc));

        DateTime afterExpiryUtc = expiresAtUtc.AddMinutes(1);
        Assert.True(MatchRequestExpiry.IsExpired(pending, afterExpiryUtc));
        Assert.Equal(MatchRequestStatus.Expired, MatchRequestExpiry.GetEffectiveStatus(pending, afterExpiryUtc));

        Assert.False(MatchRequestExpiry.IsExpired(accepted, afterExpiryUtc));
        Assert.Equal(MatchRequestStatus.Accepted, MatchRequestExpiry.GetEffectiveStatus(accepted, afterExpiryUtc));
        Assert.False(MatchRequestExpiry.IsExpired(declined, afterExpiryUtc));
        Assert.Equal(MatchRequestStatus.Declined, MatchRequestExpiry.GetEffectiveStatus(declined, afterExpiryUtc));
    }

    private static MatchRequest NewRequest(MatchRequestStatus status, DateTime expiresAtUtc)
    {
        return new MatchRequest
        {
            Id = Guid.NewGuid(),
            RequestingTeamId = RequestingTeamId,
            OpponentTeamId = OpponentTeamId,
            ProposedStartUtc = NowUtc.AddDays(2),
            ProposedEndUtc = NowUtc.AddDays(2).AddHours(1),
            MatchFormat = MatchFormat.FiveASide,
            Status = status,
            ExpiresAtUtc = expiresAtUtc,
            CreatedAtUtc = NowUtc
        };
    }

    private sealed class FixedDateTimeProvider(DateTime utcNow) : IDateTimeProvider
    {
        public DateTime Now => utcNow;

        public DateTime UtcNow => utcNow;
    }

    private sealed class MatchRequestSettings : IMatchRequestSettings
    {
        public int ExpiryWindowDays { get; init; } = 3;

        public int ExpiryLeadHours { get; init; } = 24;
    }
}

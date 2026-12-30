using FootyConnect.Application.Abstractions;
using FootyConnect.Application.MatchRequests.Create;
using FootyConnect.CrossCuttingConcerns.DateTimes;
using FootyConnect.Domain.Enums;

namespace FootyConnect.UnitTests;

public sealed class CreateMatchRequestCommandValidatorTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 28, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid CallerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid RequestingTeamId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid OpponentTeamId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    [Fact]
    public void Validate_AcceptsFutureWindowMoreThanTwentyFourHoursAway()
    {
        CreateMatchRequestCommand command = CreateCommand(
            NowUtc.AddHours(25),
            NowUtc.AddHours(26));

        Assert.True(CreateValidator().Validate(command).IsValid);
    }

    [Theory]
    [InlineData(24)]
    [InlineData(23)]
    public void Validate_RejectsStartNotMoreThanTwentyFourHoursAway(int hoursAhead)
    {
        CreateMatchRequestCommand command = CreateCommand(
            NowUtc.AddHours(hoursAhead),
            NowUtc.AddHours(hoursAhead + 1));

        Assert.False(CreateValidator().Validate(command).IsValid);
    }

    [Fact]
    public void Validate_RejectsPastStartAndInvalidWindow()
    {
        var validator = CreateValidator();

        Assert.False(validator.Validate(CreateCommand(
            NowUtc.AddDays(-1),
            NowUtc.AddDays(-1).AddHours(1))).IsValid);
        Assert.False(validator.Validate(CreateCommand(
            NowUtc.AddDays(2),
            NowUtc.AddDays(2))).IsValid);
        Assert.False(validator.Validate(CreateCommand(
            NowUtc.AddDays(2),
            NowUtc.AddDays(1))).IsValid);
    }

    [Fact]
    public void Validate_RejectsSameTeamsInvalidFormatAndLongMessage()
    {
        var validator = CreateValidator();
        CreateMatchRequestCommand valid = CreateCommand(NowUtc.AddDays(2), NowUtc.AddDays(2).AddHours(1));

        Assert.False(validator.Validate(valid with { OpponentTeamId = RequestingTeamId }).IsValid);
        Assert.False(validator.Validate(valid with { MatchFormat = (MatchFormat)999 }).IsValid);
        Assert.False(validator.Validate(valid with { Message = new string('a', 501) }).IsValid);
        Assert.True(validator.Validate(valid with { Message = new string('a', 500) }).IsValid);
    }

    [Fact]
    public void Validate_RejectsWindowWhoseComputedExpiryIsAlreadyPast()
    {
        var validator = new CreateMatchRequestCommandValidator(
            new MatchRequestSettings { ExpiryWindowDays = 0 },
            new FixedDateTimeProvider(NowUtc));
        CreateMatchRequestCommand command = CreateCommand(NowUtc.AddDays(2), NowUtc.AddDays(2).AddHours(1));

        Assert.False(validator.Validate(command).IsValid);
    }

    private static CreateMatchRequestCommandValidator CreateValidator()
    {
        return new CreateMatchRequestCommandValidator(
            new MatchRequestSettings(),
            new FixedDateTimeProvider(NowUtc));
    }

    private static CreateMatchRequestCommand CreateCommand(DateTime startUtc, DateTime endUtc)
    {
        return new CreateMatchRequestCommand(
            CallerId,
            RequestingTeamId,
            OpponentTeamId,
            startUtc,
            endUtc,
            MatchFormat.FiveASide);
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

namespace FootyConnect.Infrastructure.ConfigurationOptions;

public class MatchRequestOptions
{
    public const string SectionName = "MatchRequest";

    public int ExpiryWindowDays { get; set; } = 3;

    public int ExpiryLeadHours { get; set; } = 24;
}

namespace FootyConnect.Infrastructure.ConfigurationOptions;

public class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public int WindowSeconds { get; set; } = 60;

    public int ReadPermitLimit { get; set; } = 60;

    public int WritePermitLimit { get; set; } = 10;
}

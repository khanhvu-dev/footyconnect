namespace FootyConnect.Infrastructure.ConfigurationOptions;

public class AppSettings
{
    public ConnectionStrings ConnectionStrings { get; set; } = new ConnectionStrings();
    public JwtOptions JwtOptions { get; set; } = new JwtOptions();
    public DiscoveryOptions Discovery { get; set; } = new DiscoveryOptions();
    public MatchRequestOptions MatchRequest { get; set; } = new MatchRequestOptions();
    public RateLimitingOptions RateLimiting { get; set; } = new RateLimitingOptions();
    public IdempotencyOptions Idempotency { get; set; } = new IdempotencyOptions();
}

namespace FootyConnect.Infrastructure.ConfigurationOptions;

public class AdminOptions
{
    public const string SectionName = "Admin";

    public string Email { get; set; } = string.Empty;

    public string InitialPassword { get; set; } = string.Empty;
}
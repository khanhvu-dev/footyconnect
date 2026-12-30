namespace FootyConnect.Application.Abstractions;

public interface IMatchRequestSettings
{
    int ExpiryWindowDays { get; }

    int ExpiryLeadHours { get; }
}

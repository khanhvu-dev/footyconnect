namespace FootyConnect.CrossCuttingConcerns.DateTimes;

public interface IDateTimeProvider
{
    DateTime Now { get; }

    DateTime UtcNow { get; }
}

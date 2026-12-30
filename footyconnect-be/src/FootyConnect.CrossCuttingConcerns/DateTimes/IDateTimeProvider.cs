namespace FootyConnect.CrossCuttingConcerns.DateTimes;

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}

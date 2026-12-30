using FootyConnect.CrossCuttingConcerns.DateTimes;

namespace FootyConnect.Infrastructure.DateTimes;

public class DateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}

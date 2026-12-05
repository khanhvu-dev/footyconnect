using FootyConnect.CrossCuttingConcerns.DateTimes;

namespace FootyConnect.Infrastructure.DateTimes;

public class DateTimeProvider : IDateTimeProvider
{
    public DateTime Now => DateTime.Now;
    public DateTime UtcNow => DateTime.UtcNow;
}

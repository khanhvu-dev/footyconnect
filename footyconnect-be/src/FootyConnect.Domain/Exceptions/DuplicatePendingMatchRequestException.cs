namespace FootyConnect.Domain.Exceptions;

public sealed class DuplicatePendingMatchRequestException : Exception
{
    public DuplicatePendingMatchRequestException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

namespace FootyConnect.Application.Common.Results;

public sealed record Error(ErrorType Code, string Message)
{
    internal static readonly Error None = new(ErrorType.None, string.Empty);
    public static implicit operator Result(Error error) => Result.Failure(error);
}

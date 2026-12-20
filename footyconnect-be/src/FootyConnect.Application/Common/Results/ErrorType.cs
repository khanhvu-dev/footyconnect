using System.Text.Json.Serialization;

namespace FootyConnect.Application.Common.Results;

[JsonConverter(typeof(JsonStringEnumConverter<ErrorType>))]
public enum ErrorType
{
    None,
    ValidationError,
    UnauthorizedError,
    NotFoundError,
    InternalServerError,
    ForbiddenError,
    ConflictError,
    TooManyRequestsError
}
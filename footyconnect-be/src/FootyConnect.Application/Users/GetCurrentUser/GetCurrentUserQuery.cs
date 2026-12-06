namespace FootyConnect.Application.Users.GetCurrentUser;

public record GetCurrentUserQuery(Guid UserId) : Abstractions.Queries.IQuery<DTOs.UserDto>;

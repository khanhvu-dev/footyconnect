using FootyConnect.Application.Abstractions.Queries;
using FootyConnect.Application.Common.Results;
using FootyConnect.Application.Users.DTOs;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Repositories;

namespace FootyConnect.Application.Users.GetCurrentUser;

public class GetCurrentUserQueryHandler(IUserRepository userRepository)
    : IQueryHandler<GetCurrentUserQuery, UserDto>
{
    private readonly IUserRepository _userRepository = userRepository;

    public async Task<Result<UserDto>> HandleAsync(GetCurrentUserQuery query, CancellationToken cancellationToken)
    {
        User? user = await _userRepository.GetByIdAsync(query.UserId, cancellationToken);

        if (user is null)
        {
            return Result.Failure<UserDto>(new Error(ErrorType.NotFoundError, "User not found"));
        }

        return Result.Success(user.ToDto());
    }
}

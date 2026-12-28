using Asp.Versioning;
using FootyConnect.Application.Common;
using FootyConnect.Application.Common.Results;
using FootyConnect.Application.Users.DTOs;
using FootyConnect.Application.Users.GetCurrentUser;
using FootyConnect.Application.Users.Login;
using FootyConnect.Application.Users.Register;
using FootyConnect.WebAPI.Models.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace FootyConnect.WebAPI.Controllers;

[ApiController]
[ApiVersionNeutral]
[Route("api/users")]
public class UsersController(Dispatcher dispatcher) : ControllerBase  
{
    private readonly Dispatcher _dispatcher = dispatcher;

    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<Result<UserLoginDto>>> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await _dispatcher.DispatchAsync(new LoginCommand(
            request.Email ?? string.Empty,
            request.Password ?? string.Empty), cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<Result<UserDto>>> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await _dispatcher.DispatchAsync(new RegisterCommand(
            request.Email ?? string.Empty,
            request.Password ?? string.Empty), cancellationToken);

        return result.ToActionResult();
    }

    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<Result<UserDto>>> GetCurrentUser(CancellationToken cancellationToken)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

        if (userId is null || !Guid.TryParse(userId, out Guid id))
        {
            return Unauthorized();
        }

        var result = await _dispatcher.DispatchAsync(new GetCurrentUserQuery(id), cancellationToken);

        return result.ToActionResult();
    }
}

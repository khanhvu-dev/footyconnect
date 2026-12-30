using Asp.Versioning;
using FootyConnect.Application.Common;
using FootyConnect.Application.Common.Results;
using FootyConnect.Application.Discovery.DTOs;
using FootyConnect.Application.Discovery.GetDiscoveryFeed;
using FootyConnect.WebAPI.Models.V2.Discovery;
using FootyConnect.WebAPI.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace FootyConnect.WebAPI.Controllers.V2;

[ApiController]
[ApiVersion("2.0")]
[Authorize]
[Route("api/v{version:apiVersion}/discovery")]
public sealed class DiscoveryV2Controller(Dispatcher dispatcher) : ControllerBase
{
    private readonly Dispatcher _dispatcher = dispatcher;

    [HttpGet("teams")]
    [EnableRateLimiting(RateLimitPolicies.V2Read)]
    public async Task<ActionResult<Result<PagedResult<DiscoveryTeamDto>>>> GetTeams(
        [FromQuery] GetDiscoveryTeamsRequest request,
        CancellationToken cancellationToken)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (userId is null || !Guid.TryParse(userId, out Guid callerId))
        {
            return Unauthorized();
        }

        Result<PagedResult<DiscoveryTeamDto>> result = await _dispatcher.DispatchAsync(
            new GetDiscoveryFeedQuery(
                callerId,
                request.Name,
                request.SkillLevel,
                request.MatchFormat,
                request.BusyFromUtc,
                request.BusyToUtc,
                request.Page,
                request.PageSize,
                request.TeamId),
            cancellationToken);

        return result.ToActionResult();
    }
}

using Asp.Versioning;
using FootyConnect.Application.Common;
using FootyConnect.Application.Common.Results;
using FootyConnect.Application.Matches.Cancel;
using FootyConnect.Application.Matches.DTOs;
using FootyConnect.Application.Matches.Get;
using FootyConnect.WebAPI.Filters;
using FootyConnect.WebAPI.Models.V2.Matches;
using FootyConnect.WebAPI.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace FootyConnect.WebAPI.Controllers.V2;

[ApiController]
[ApiVersion("2.0")]
[Authorize]
[Route("api/v{version:apiVersion}/matches")]
public sealed class MatchesV2Controller(Dispatcher dispatcher) : ControllerBase
{
    private readonly Dispatcher _dispatcher = dispatcher;

    [HttpGet("{id:guid}")]
    [EnableRateLimiting(RateLimitPolicies.V2Read)]
    public async Task<ActionResult<Result<MatchDto>>> Get(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!TryGetCallerUserId(out Guid callerId))
        {
            return Unauthorized();
        }

        Result<MatchDto> result = await _dispatcher.DispatchAsync(
            new GetMatchQuery(id, callerId),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost("{id:guid}/cancel")]
    [EnableRateLimiting(RateLimitPolicies.V2Write)]
    [ServiceFilter(typeof(IdempotencyFilter))]
    public async Task<ActionResult<Result<MatchDto>>> Cancel(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CancelMatchRequest? request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCallerUserId(out Guid callerId))
        {
            return Unauthorized();
        }

        Result result = await _dispatcher.DispatchAsync(
            new CancelMatchCommand(id, callerId, request?.Reason),
            cancellationToken);

        if (result.IsFailure)
        {
            return result.ToActionResult();
        }

        Result<MatchDto> matchResult = await _dispatcher.DispatchAsync(
            new GetMatchQuery(id, callerId),
            cancellationToken);

        return matchResult.ToActionResult();
    }

    private bool TryGetCallerUserId(out Guid callerId)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (userId is null || !Guid.TryParse(userId, out callerId))
        {
            callerId = Guid.Empty;
            return false;
        }

        return true;
    }
}

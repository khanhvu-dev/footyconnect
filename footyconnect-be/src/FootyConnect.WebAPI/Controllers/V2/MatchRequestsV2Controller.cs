using Asp.Versioning;
using FootyConnect.Application.Common;
using FootyConnect.Application.Common.Results;
using FootyConnect.Application.MatchRequests.Accept;
using FootyConnect.Application.MatchRequests.Cancel;
using FootyConnect.Application.MatchRequests.Create;
using FootyConnect.Application.MatchRequests.DTOs;
using FootyConnect.Application.MatchRequests.Decline;
using FootyConnect.Application.MatchRequests.Get;
using FootyConnect.Application.MatchRequests.List;
using FootyConnect.WebAPI.Filters;
using FootyConnect.WebAPI.Models.V2.MatchRequests;
using FootyConnect.WebAPI.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace FootyConnect.WebAPI.Controllers.V2;

[ApiController]
[ApiVersion("2.0")]
[Authorize]
[Route("api/v{version:apiVersion}/match-requests")]
public sealed class MatchRequestsV2Controller(Dispatcher dispatcher) : ControllerBase
{
    private readonly Dispatcher _dispatcher = dispatcher;

    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.V2Write)]
    [ServiceFilter(typeof(IdempotencyFilter))]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<ActionResult<Result<MatchRequestDto>>> Create(
        [FromBody] CreateMatchRequestRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCallerUserId(out Guid callerId))
        {
            return Unauthorized();
        }

        Result<MatchRequestDto> result = await _dispatcher.DispatchAsync(
            new CreateMatchRequestCommand(
                callerId,
                request.RequestingTeamId,
                request.OpponentTeamId,
                request.ProposedStartUtc,
                request.ProposedEndUtc,
                request.MatchFormat,
                request.Message),
            cancellationToken);

        if (result.IsFailure)
        {
            return result.ToActionResult();
        }

        return result.ToCreatedActionResult($"/api/v2/match-requests/{result.Value.Id}");
    }

    [HttpGet]
    [EnableRateLimiting(RateLimitPolicies.V2Read)]
    public async Task<ActionResult<Result<PagedResult<MatchRequestDto>>>> List(
        [FromQuery] GetMatchRequestsRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCallerUserId(out Guid callerId))
        {
            return Unauthorized();
        }

        Result<PagedResult<MatchRequestDto>> result = await _dispatcher.DispatchAsync(
            new GetMatchRequestsQuery(
                callerId,
                request.Direction,
                request.Status,
                request.Page,
                request.PageSize),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("{id:guid}")]
    [EnableRateLimiting(RateLimitPolicies.V2Read)]
    public async Task<ActionResult<Result<MatchRequestDto>>> Get(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!TryGetCallerUserId(out Guid callerId))
        {
            return Unauthorized();
        }

        Result<MatchRequestDto> result = await _dispatcher.DispatchAsync(
            new GetMatchRequestQuery(id, callerId),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost("{id:guid}/accept")]
    [EnableRateLimiting(RateLimitPolicies.V2Write)]
    [ServiceFilter(typeof(IdempotencyFilter))]
    public async Task<ActionResult<Result<MatchRequestDto>>> Accept(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!TryGetCallerUserId(out Guid callerId))
        {
            return Unauthorized();
        }

        Result result = await _dispatcher.DispatchAsync(
            new AcceptMatchRequestCommand(id, callerId),
            cancellationToken);

        if (result.IsFailure)
        {
            return result.ToActionResult();
        }

        return await GetMatchRequestResultAsync(id, callerId, cancellationToken);
    }

    [HttpPost("{id:guid}/decline")]
    [EnableRateLimiting(RateLimitPolicies.V2Write)]
    [ServiceFilter(typeof(IdempotencyFilter))]
    public async Task<ActionResult<Result<MatchRequestDto>>> Decline(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!TryGetCallerUserId(out Guid callerId))
        {
            return Unauthorized();
        }

        Result result = await _dispatcher.DispatchAsync(
            new DeclineMatchRequestCommand(id, callerId),
            cancellationToken);

        if (result.IsFailure)
        {
            return result.ToActionResult();
        }

        return await GetMatchRequestResultAsync(id, callerId, cancellationToken);
    }

    [HttpPost("{id:guid}/cancel")]
    [EnableRateLimiting(RateLimitPolicies.V2Write)]
    [ServiceFilter(typeof(IdempotencyFilter))]
    public async Task<ActionResult<Result<MatchRequestDto>>> Cancel(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!TryGetCallerUserId(out Guid callerId))
        {
            return Unauthorized();
        }

        Result result = await _dispatcher.DispatchAsync(
            new CancelMatchRequestCommand(id, callerId),
            cancellationToken);

        if (result.IsFailure)
        {
            return result.ToActionResult();
        }

        return await GetMatchRequestResultAsync(id, callerId, cancellationToken);
    }

    private async Task<ActionResult<Result<MatchRequestDto>>> GetMatchRequestResultAsync(
        Guid id,
        Guid callerId,
        CancellationToken cancellationToken)
    {
        Result<MatchRequestDto> result = await _dispatcher.DispatchAsync(
            new GetMatchRequestQuery(id, callerId),
            cancellationToken);

        return result.ToActionResult();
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

using FootyConnect.Application.Common.Results;
using Microsoft.AspNetCore.Mvc;

namespace FootyConnect.WebAPI;

public static class ResultExtensions
{
    public static ActionResult ToActionResult(this Result result)
    {
        if (!result.IsSuccess)
        {
            return MapErrorResponse(result.Error, result);  
        }

        return new OkObjectResult(result);
    }

    public static ActionResult ToActionResult<T>(this Result<T> result, bool created = false, string? uri = null)
    {
        if (!result.IsSuccess)
        {
            return MapErrorResponse(result.Error, result);
        }

        if (created && uri != null)
        {
            return new CreatedResult(uri, result.Value);
        }

        return new OkObjectResult(result);
    }

    public static ActionResult ToCreatedActionResult<T>(this Result<T> result, string uri)
    {
        if (!result.IsSuccess)
        {
            return MapErrorResponse(result.Error, result);
        }

        return new CreatedResult(uri, result);
    }

    private static ActionResult MapErrorResponse(Error error, Result result)
    {
        return error.Code switch
        {
            ErrorType.ValidationError => new BadRequestObjectResult(result),
            ErrorType.NotFoundError => new NotFoundObjectResult(result),
            ErrorType.InternalServerError => new ObjectResult(result) { StatusCode = 500 },
            ErrorType.ForbiddenError => new ForbidResult(),
            ErrorType.UnauthorizedError => new UnauthorizedResult(),
            ErrorType.ConflictError => new ConflictObjectResult(result),
            ErrorType.TooManyRequestsError => new ObjectResult(result) { StatusCode = 429 },
            _ => new ObjectResult(result) { StatusCode = 500 }
        };
    }
}

using System.Security.Claims;
using System.Text;
using System.Text.Json;
using FootyConnect.Application.Abstractions;
using FootyConnect.Application.Common.Idempotency;
using FootyConnect.Application.Common.Results;
using FootyConnect.CrossCuttingConcerns.DateTimes;
using FootyConnect.Domain.Entities;
using FootyConnect.Infrastructure.ConfigurationOptions;
using FootyConnect.WebAPI.Idempotency;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace FootyConnect.WebAPI.Filters;

public sealed class IdempotencyFilter(
    IIdempotencyStore idempotencyStore,
    IDateTimeProvider dateTimeProvider,
    IOptions<IdempotencyOptions> idempotencyOptions,
    IOptions<JsonOptions> jsonOptions,
    IdempotencyLockProvider lockProvider) : IAsyncResourceFilter
{
    public const string ReplayHeaderName = "Idempotent-Replay";

    public async Task OnResourceExecutionAsync(
        ResourceExecutingContext context,
        ResourceExecutionDelegate next)
    {
        HttpContext httpContext = context.HttpContext;
        IdempotencyOptions options = idempotencyOptions.Value;

        if (!TryGetUserId(httpContext.User, out Guid userId))
        {
            await WriteResultAsync(
                httpContext,
                StatusCodes.Status401Unauthorized,
                Result.Failure(new Error(ErrorType.UnauthorizedError, "Authentication is required.")));
            return;
        }

        if (!TryGetKey(httpContext.Request, options, out string key, out string? validationMessage))
        {
            await WriteResultAsync(
                httpContext,
                StatusCodes.Status400BadRequest,
                Result.Failure(new Error(ErrorType.ValidationError, validationMessage!)));
            return;
        }

        byte[] requestBody = await ReadRequestBodyAsync(httpContext.Request, httpContext.RequestAborted);
        string method = httpContext.Request.Method;
        string path = httpContext.Request.Path.Value ?? string.Empty;
        string requestHash = IdempotencyRequestHash.Compute(method, path, requestBody);

        IdempotencyRecord? existing = await idempotencyStore.TryGetAsync(
            userId,
            key,
            httpContext.RequestAborted);
        if (existing is not null)
        {
            await ReplayOrConflictAsync(
                httpContext,
                existing,
                method,
                path,
                requestHash,
                httpContext.RequestAborted);
            return;
        }

        await using (await lockProvider.AcquireAsync(userId, key, httpContext.RequestAborted))
        {
            existing = await idempotencyStore.TryGetAsync(
                userId,
                key,
                httpContext.RequestAborted);
            if (existing is not null)
            {
                await ReplayOrConflictAsync(
                    httpContext,
                    existing,
                    method,
                    path,
                    requestHash,
                    httpContext.RequestAborted);
                return;
            }

            await ExecuteAndStoreAsync(
                context,
                next,
                userId,
                key,
                method,
                path,
                requestHash,
                options);
        }
    }

    private async Task ExecuteAndStoreAsync(
        ResourceExecutingContext context,
        ResourceExecutionDelegate next,
        Guid userId,
        string key,
        string method,
        string path,
        string requestHash,
        IdempotencyOptions options)
    {
        HttpContext httpContext = context.HttpContext;
        CancellationToken cancellationToken = httpContext.RequestAborted;
        Stream originalBody = httpContext.Response.Body;
        using var responseBuffer = new MemoryStream();
        httpContext.Response.Body = responseBuffer;

        try
        {
            await next();
            httpContext.Response.Body = originalBody;

            byte[] responseBytes = responseBuffer.ToArray();
            int statusCode = httpContext.Response.StatusCode;
            string? contentType = httpContext.Response.ContentType;

            if (statusCode < StatusCodes.Status500InternalServerError)
            {
                DateTime nowUtc = dateTimeProvider.UtcNow;
                var record = new IdempotencyRecord
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    Key = key,
                    Method = method,
                    Path = path,
                    RequestHash = requestHash,
                    StatusCode = statusCode,
                    ContentType = contentType,
                    ResponseBody = Encoding.UTF8.GetString(responseBytes),
                    CreatedAtUtc = nowUtc,
                    ExpiresAtUtc = nowUtc.AddHours(options.RetentionHours)
                };

                bool saved = await idempotencyStore.SaveAsync(record, cancellationToken);
                if (!saved)
                {
                    IdempotencyRecord? existing = await idempotencyStore.TryGetAsync(
                        userId,
                        key,
                        cancellationToken);
                    if (existing is not null)
                    {
                        await ReplayOrConflictAsync(
                            httpContext,
                            existing,
                            method,
                            path,
                            requestHash,
                            cancellationToken);
                        return;
                    }
                }
            }

            httpContext.Response.ContentLength = responseBytes.Length;
            await httpContext.Response.Body.WriteAsync(responseBytes, cancellationToken);
        }
        finally
        {
            httpContext.Response.Body = originalBody;
        }
    }

    private async Task ReplayOrConflictAsync(
        HttpContext httpContext,
        IdempotencyRecord record,
        string method,
        string path,
        string requestHash,
        CancellationToken cancellationToken)
    {
        bool isSameRequest = string.Equals(record.Method, method, StringComparison.Ordinal)
            && string.Equals(record.Path, path, StringComparison.Ordinal)
            && string.Equals(record.RequestHash, requestHash, StringComparison.Ordinal);

        if (!isSameRequest)
        {
            await WriteResultAsync(
                httpContext,
                StatusCodes.Status409Conflict,
                Result.Failure(new Error(
                    ErrorType.ConflictError,
                    "The idempotency key has already been used for a different request.")));
            return;
        }

        httpContext.Response.StatusCode = record.StatusCode;
        if (!string.IsNullOrEmpty(record.ContentType))
        {
            httpContext.Response.ContentType = record.ContentType;
        }

        httpContext.Response.Headers[ReplayHeaderName] = "true";
        byte[] responseBytes = Encoding.UTF8.GetBytes(record.ResponseBody);
        httpContext.Response.ContentLength = responseBytes.Length;
        await httpContext.Response.Body.WriteAsync(responseBytes, cancellationToken);
    }

    private async Task WriteResultAsync(
        HttpContext httpContext,
        int statusCode,
        Result result)
    {
        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.ContentType = "application/json; charset=utf-8";
        httpContext.Response.Headers.Remove("Location");

        string json = JsonSerializer.Serialize(result, jsonOptions.Value.JsonSerializerOptions);
        byte[] responseBytes = Encoding.UTF8.GetBytes(json);
        httpContext.Response.ContentLength = responseBytes.Length;
        await httpContext.Response.Body.WriteAsync(responseBytes, httpContext.RequestAborted);
    }

    private static async Task<byte[]> ReadRequestBodyAsync(
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        request.EnableBuffering();
        if (request.Body.CanSeek)
        {
            request.Body.Position = 0;
        }

        using var buffer = new MemoryStream();
        await request.Body.CopyToAsync(buffer, cancellationToken);

        if (request.Body.CanSeek)
        {
            request.Body.Position = 0;
        }

        return buffer.ToArray();
    }

    private static bool TryGetKey(
        HttpRequest request,
        IdempotencyOptions options,
        out string key,
        out string? validationMessage)
    {
        key = string.Empty;
        validationMessage = null;

        if (!request.Headers.TryGetValue(options.HeaderName, out StringValues values) || values.Count != 1)
        {
            validationMessage = $"The {options.HeaderName} header is required.";
            return false;
        }

        string? candidate = values[0];
        if (string.IsNullOrWhiteSpace(candidate) || candidate.Length > options.MaxKeyLength)
        {
            validationMessage = $"The {options.HeaderName} header must be between 1 and {options.MaxKeyLength} characters.";
            return false;
        }

        key = candidate;
        return true;
    }

    private static bool TryGetUserId(ClaimsPrincipal principal, out Guid userId)
    {
        string? userIdValue = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("sub");

        if (userIdValue is null || !Guid.TryParse(userIdValue, out userId))
        {
            userId = Guid.Empty;
            return false;
        }

        return true;
    }
}

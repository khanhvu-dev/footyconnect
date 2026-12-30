using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.RateLimiting;
using FootyConnect.Application.Common.Results;
using FootyConnect.Infrastructure.ConfigurationOptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace FootyConnect.WebAPI.RateLimiting;

public static class RateLimitingExtensions
{
    public static IServiceCollection AddV2RateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(RateLimitPolicies.V2Read, httpContext =>
            {
                RateLimitingOptions rateLimitingOptions = httpContext.RequestServices
                    .GetRequiredService<IOptions<RateLimitingOptions>>()
                    .Value;
                return RateLimitPartition.GetFixedWindowLimiter(
                    GetPartitionKey(httpContext),
                    _ => CreateLimiterOptions(rateLimitingOptions.ReadPermitLimit, rateLimitingOptions));
            });

            options.AddPolicy(RateLimitPolicies.V2Write, httpContext =>
            {
                RateLimitingOptions rateLimitingOptions = httpContext.RequestServices
                    .GetRequiredService<IOptions<RateLimitingOptions>>()
                    .Value;
                return RateLimitPartition.GetFixedWindowLimiter(
                    GetPartitionKey(httpContext),
                    _ => CreateLimiterOptions(rateLimitingOptions.WritePermitLimit, rateLimitingOptions));
            });

            options.OnRejected = async (context, cancellationToken) =>
            {
                HttpContext httpContext = context.HttpContext;
                httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
                {
                    int retryAfterSeconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
                    httpContext.Response.Headers.RetryAfter =
                        retryAfterSeconds.ToString(CultureInfo.InvariantCulture);
                }

                Result result = Result.Failure(new Error(
                    ErrorType.TooManyRequestsError,
                    "Too many requests. Please try again later."));
                JsonOptions jsonOptions = httpContext.RequestServices
                    .GetRequiredService<IOptions<JsonOptions>>()
                    .Value;
                string json = JsonSerializer.Serialize(result, jsonOptions.JsonSerializerOptions);

                httpContext.Response.ContentType = "application/json; charset=utf-8";
                await httpContext.Response.WriteAsync(json, cancellationToken);
            };
        });

        return services;
    }

    private static FixedWindowRateLimiterOptions CreateLimiterOptions(
        int permitLimit,
        RateLimitingOptions rateLimitingOptions)
    {
        return new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.FromSeconds(rateLimitingOptions.WindowSeconds),
            QueueLimit = 0,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            AutoReplenishment = true
        };
    }

    private static string GetPartitionKey(HttpContext httpContext)
    {
        string? userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? httpContext.User.FindFirstValue("sub");

        return userId is not null ? $"user:{userId}" : "anonymous";
    }
}

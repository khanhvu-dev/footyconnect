using System.Net.Http.Json;

namespace FootyConnect.IntegrationTests.Infrastructure;

public static class TestHttpClientExtensions
{
    public const string IdempotencyKeyHeaderName = "Idempotency-Key";

    public static async Task<HttpResponseMessage> PostWithKeyAsync(
        this HttpClient client,
        string requestUri,
        string? key = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, requestUri);
        request.Headers.Add(IdempotencyKeyHeaderName, key ?? Guid.NewGuid().ToString("N"));
        return await client.SendAsync(request);
    }

    public static async Task<HttpResponseMessage> PostJsonWithKeyAsync(
        this HttpClient client,
        string requestUri,
        object? value,
        string? key = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, requestUri);
        request.Headers.Add(IdempotencyKeyHeaderName, key ?? Guid.NewGuid().ToString("N"));
        if (value is not null)
        {
            request.Content = JsonContent.Create(value);
        }

        return await client.SendAsync(request);
    }
}

using System.Text.Json.Serialization;
using FootyConnect.Application.Common.Links;

namespace FootyConnect.Application.Common;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize)
{
    [JsonPropertyName("_links")]
    public IReadOnlyDictionary<string, LinkDto> Links { get; init; } = new Dictionary<string, LinkDto>();
}

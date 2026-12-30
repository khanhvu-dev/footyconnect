using FootyConnect.Application.MatchRequests.List;
using FootyConnect.Domain.Enums;

namespace FootyConnect.WebAPI.Models.V2.MatchRequests;

public sealed class GetMatchRequestsRequest
{
    public MatchRequestDirection? Direction { get; set; }

    public MatchRequestStatus? Status { get; set; }

    public int? Page { get; set; }

    public int? PageSize { get; set; }
}

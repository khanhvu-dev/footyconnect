using FootyConnect.Application.Abstractions;
using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;

namespace FootyConnect.Application.MatchRequests;

public static class MatchRequestExpiry
{
    public static DateTime CalculateExpiresAtUtc(
        DateTime nowUtc,
        DateTime proposedStartUtc,
        IMatchRequestSettings settings)
    {
        DateTime windowExpiry = nowUtc.AddDays(settings.ExpiryWindowDays);
        DateTime leadExpiry = proposedStartUtc.AddHours(-settings.ExpiryLeadHours);
        return windowExpiry <= leadExpiry ? windowExpiry : leadExpiry;
    }

    public static bool IsExpired(MatchRequest request, DateTime nowUtc)
    {
        return request.Status == MatchRequestStatus.Pending && nowUtc >= request.ExpiresAtUtc;
    }

    public static MatchRequestStatus GetEffectiveStatus(MatchRequest request, DateTime nowUtc)
    {
        return IsExpired(request, nowUtc) ? MatchRequestStatus.Expired : request.Status;
    }
}

using Claims.Api.Domain;

namespace Claims.Api.Endpoints;

public record SubmitClaimRequest(ClaimType Type, string PolicyNumber, DateOnly IncidentDate, string Description, decimal AmountClaimed, string Market);
public record TextRequest(string Text);
public record AmountRequest(decimal Amount, string? Reason);

public record ClaimSummary(Guid Id, string Reference, ClaimType Type, string Market, ClaimStatus Status,
    decimal AmountClaimed, decimal? ReserveAmount, string? AssignedOfficerId, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, int AgeDays);

public record ClaimDetail(ClaimSummary Summary, string ClaimantId, string PolicyNumber, DateOnly IncidentDate, string Description,
    string? DecisionReason, decimal? SettledAmount, IEnumerable<ClaimEvent> History, IEnumerable<InfoRequest> InfoRequests);

public static class Map
{
    public static ClaimSummary Summary(Claim c) => new(c.Id, c.Reference, c.Type, c.Market, c.Status, c.AmountClaimed,
        c.ReserveAmount, c.AssignedOfficerId, c.CreatedAt, c.UpdatedAt, (int)(DateTimeOffset.UtcNow - c.CreatedAt).TotalDays);

    public static ClaimDetail Detail(Claim c) => new(Summary(c), c.ClaimantId, c.PolicyNumber, c.IncidentDate, c.Description,
        c.DecisionReason, c.SettledAmount, c.History.OrderBy(h => h.At), c.InfoRequests.OrderBy(r => r.AskedAt));
}

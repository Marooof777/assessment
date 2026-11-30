namespace Claims.Api.Domain;

public class DomainException(string message) : Exception(message);

/// <summary>All state transitions live here so the rules are testable without HTTP or a DB.</summary>
public static class ClaimWorkflow
{
    static readonly Dictionary<ClaimStatus, ClaimStatus[]> Allowed = new()
    {
        [ClaimStatus.Submitted] = [ClaimStatus.UnderReview],
        [ClaimStatus.UnderReview] = [ClaimStatus.InfoRequested, ClaimStatus.Approved, ClaimStatus.Rejected],
        [ClaimStatus.InfoRequested] = [ClaimStatus.UnderReview, ClaimStatus.Rejected],
        [ClaimStatus.Approved] = [ClaimStatus.Settled],
        [ClaimStatus.Rejected] = [],
        [ClaimStatus.Settled] = [],
    };

    public static bool CanMove(ClaimStatus from, ClaimStatus to) => Allowed[from].Contains(to);

    static void Move(Claim c, ClaimStatus to, string actor, string evt, string? note = null)
    {
        if (!CanMove(c.Status, to))
            throw new DomainException($"Cannot move claim from {c.Status} to {to}");
        c.Status = to;
        c.UpdatedAt = DateTimeOffset.UtcNow;
        c.History.Add(new ClaimEvent { ClaimId = c.Id, Type = evt, ActorId = actor, Note = note });
    }

    public static void Assign(Claim c, string officerId)
    {
        if (c.Status == ClaimStatus.Submitted) Move(c, ClaimStatus.UnderReview, officerId, "Assigned");
        else if (!c.IsOpen) throw new DomainException("Closed claims cannot be reassigned");
        else c.History.Add(new ClaimEvent { ClaimId = c.Id, Type = "Reassigned", ActorId = officerId });
        c.AssignedOfficerId = officerId;
    }

    static void RequireOwner(Claim c, string officerId)
    {
        if (c.AssignedOfficerId != officerId) throw new DomainException("Only the assigned officer can act on this claim");
    }

    public static void SetReserve(Claim c, string officerId, decimal amount)
    {
        RequireOwner(c, officerId);
        if (amount < 0) throw new DomainException("Reserve cannot be negative");
        if (!c.IsOpen) throw new DomainException("Claim is closed");
        c.ReserveAmount = amount;
        c.History.Add(new ClaimEvent { ClaimId = c.Id, Type = "ReserveSet", ActorId = officerId, Note = amount.ToString("0.00") });
    }

    public static void RequestInfo(Claim c, string officerId, string question)
    {
        RequireOwner(c, officerId);
        if (string.IsNullOrWhiteSpace(question)) throw new DomainException("Question is required");
        Move(c, ClaimStatus.InfoRequested, officerId, "InfoRequested", question);
        c.InfoRequests.Add(new InfoRequest { ClaimId = c.Id, Question = question });
    }

    public static void ProvideInfo(Claim c, string claimantId, string answer)
    {
        if (c.ClaimantId != claimantId) throw new DomainException("Not your claim");
        var open = c.InfoRequests.FirstOrDefault(r => r.Answer == null)
                   ?? throw new DomainException("No open information request");
        open.Answer = answer;
        open.AnsweredAt = DateTimeOffset.UtcNow;
        Move(c, ClaimStatus.UnderReview, claimantId, "InfoProvided", answer);
    }

    public static void Approve(Claim c, string officerId, decimal amount, string? reason)
    {
        RequireOwner(c, officerId);
        if (amount <= 0 || amount > c.AmountClaimed) throw new DomainException("Approved amount must be > 0 and ≤ amount claimed");
        c.ReserveAmount = amount;
        c.DecisionReason = reason;
        Move(c, ClaimStatus.Approved, officerId, "Approved", reason);
    }

    public static void Reject(Claim c, string officerId, string reason)
    {
        RequireOwner(c, officerId);
        if (string.IsNullOrWhiteSpace(reason)) throw new DomainException("A rejection reason is required");
        c.DecisionReason = reason;
        Move(c, ClaimStatus.Rejected, officerId, "Rejected", reason);
    }

    public static void Settle(Claim c, string officerId)
    {
        RequireOwner(c, officerId);
        Move(c, ClaimStatus.Settled, officerId, "Settled");
        c.SettledAmount = c.ReserveAmount;
    }
}

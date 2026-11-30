namespace Claims.Api.Domain;

public enum ClaimType { Motor, Property }
public enum ClaimStatus { Submitted, UnderReview, InfoRequested, Approved, Rejected, Settled }
public enum Role { Claimant, Officer, Manager }

public class Claim
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Reference { get; set; } = "";
    public string ClaimantId { get; set; } = "";
    public string Market { get; set; } = "SG";
    public ClaimType Type { get; set; }
    public string PolicyNumber { get; set; } = "";
    public DateOnly IncidentDate { get; set; }
    public string Description { get; set; } = "";
    public decimal AmountClaimed { get; set; }
    /// <summary>Officer's estimate of what we will pay; drives exposure reporting.</summary>
    public decimal? ReserveAmount { get; set; }
    public decimal? SettledAmount { get; set; }
    public ClaimStatus Status { get; set; } = ClaimStatus.Submitted;
    public string? AssignedOfficerId { get; set; }
    public string? DecisionReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<ClaimEvent> History { get; set; } = new();
    public List<InfoRequest> InfoRequests { get; set; } = new();

    public bool IsOpen => Status is not (ClaimStatus.Rejected or ClaimStatus.Settled);
    /// <summary>Outstanding liability: reserve if set, else claimed amount, for open claims only.</summary>
    public decimal OutstandingExposure => IsOpen ? (ReserveAmount ?? AmountClaimed) : 0m;
}

public class ClaimEvent
{
    public long Id { get; set; }
    public Guid ClaimId { get; set; }
    public string Type { get; set; } = "";
    public string ActorId { get; set; } = "";
    public string? Note { get; set; }
    public DateTimeOffset At { get; set; } = DateTimeOffset.UtcNow;
}

public class InfoRequest
{
    public long Id { get; set; }
    public Guid ClaimId { get; set; }
    public string Question { get; set; } = "";
    public string? Answer { get; set; }
    public DateTimeOffset AskedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? AnsweredAt { get; set; }
}

/// <summary>Transactional outbox row: written in the same DB transaction as the state change,
/// published to Kafka by a background worker. Avoids dual-write inconsistency.</summary>
public class OutboxMessage
{
    public long Id { get; set; }
    public string Topic { get; set; } = "";
    public string Key { get; set; } = "";
    public string Payload { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? PublishedAt { get; set; }
}

using System.Text.Json;
using Claims.Api.Data;
using Claims.Api.Domain;

namespace Claims.Api.Messaging;

public record ClaimEventMessage(Guid ClaimId, string Reference, string EventType, string Status,
    string ClaimantId, string? AssignedOfficerId, decimal Exposure, DateTimeOffset At);

public static class Topics
{
    public const string ClaimEvents = "claims.lifecycle.v1";
}

public static class OutboxWriter
{
    /// <summary>Queue an event in the same unit of work as the claim change.</summary>
    public static void Enqueue(ClaimsDb db, Claim c, string eventType)
    {
        var msg = new ClaimEventMessage(c.Id, c.Reference, eventType, c.Status.ToString(), c.ClaimantId,
            c.AssignedOfficerId, c.OutstandingExposure, DateTimeOffset.UtcNow);
        db.Outbox.Add(new OutboxMessage
        {
            Topic = Topics.ClaimEvents,
            Key = c.Id.ToString(), // keyed by claim → per-claim ordering within a partition
            Payload = JsonSerializer.Serialize(msg),
        });
    }
}

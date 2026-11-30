using Claims.Api.Domain;

namespace Claims.Api.Data;

public static class Seed
{
    public static void Run(ClaimsDb db)
    {
        if (db.Claims.Any()) return;
        var rnd = new Random(42);
        string[] markets = ["SG", "HK", "AU", "MY", "TH", "ID"];
        for (var i = 1; i <= 12; i++)
        {
            var c = new Claim
            {
                Reference = $"CLM-{DateTime.UtcNow:yyyy}-{i:D5}",
                ClaimantId = i % 2 == 0 ? "claimant-1" : "claimant-2",
                Market = markets[i % markets.Length],
                Type = i % 3 == 0 ? ClaimType.Property : ClaimType.Motor,
                PolicyNumber = $"POL-{1000 + i}",
                IncidentDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-i * 3)),
                Description = i % 3 == 0 ? "Water damage to kitchen after pipe burst" : "Rear-end collision at junction",
                AmountClaimed = rnd.Next(500, 25000),
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-i),
            };
            c.History.Add(new ClaimEvent { ClaimId = c.Id, Type = "Submitted", ActorId = c.ClaimantId, At = c.CreatedAt });
            if (i > 4) ClaimWorkflow.Assign(c, i % 2 == 0 ? "officer-1" : "officer-2");
            if (i > 8) ClaimWorkflow.Approve(c, c.AssignedOfficerId!, c.AmountClaimed * 0.8m, "Covered under policy");
            if (i == 12) ClaimWorkflow.Settle(c, c.AssignedOfficerId!);
            db.Claims.Add(c);
        }
        db.SaveChanges();
    }
}

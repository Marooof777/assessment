using Claims.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Data;

public class ClaimsDb(DbContextOptions<ClaimsDb> options) : DbContext(options)
{
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<ClaimEvent> ClaimEvents => Set<ClaimEvent>();
    public DbSet<InfoRequest> InfoRequests => Set<InfoRequest>();
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Claim>(e =>
        {
            e.HasIndex(x => x.Reference).IsUnique();
            e.HasIndex(x => new { x.Status, x.AssignedOfficerId });
            e.HasIndex(x => x.ClaimantId);
            e.Property(x => x.Status).HasConversion<string>();
            e.Property(x => x.Type).HasConversion<string>();
            // SQLite has no decimal type; store as double for the demo (would be numeric(18,2) on Postgres/SQL Server).
            e.Property(x => x.AmountClaimed).HasConversion<double>();
            e.Property(x => x.ReserveAmount).HasConversion<double?>();
            e.Property(x => x.SettledAmount).HasConversion<double?>();
            e.HasMany(x => x.History).WithOne().HasForeignKey(x => x.ClaimId);
            e.HasMany(x => x.InfoRequests).WithOne().HasForeignKey(x => x.ClaimId);
            e.Ignore(x => x.IsOpen);
            e.Ignore(x => x.OutstandingExposure);
        });
        b.Entity<OutboxMessage>().HasIndex(x => x.PublishedAt);
    }
}

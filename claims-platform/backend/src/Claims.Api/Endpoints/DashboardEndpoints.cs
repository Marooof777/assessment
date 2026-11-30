using Claims.Api.Data;
using Claims.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Endpoints;

public static class DashboardEndpoints
{
    public static void MapDashboard(this WebApplication app)
    {
        var g = app.MapGroup("/api/dashboard").WithTags("Dashboard");

        g.MapGet("/workload", async (HttpContext ctx, ClaimsDb db) =>
        {
            if (!CurrentUser.From(ctx).IsStaff) return Results.Forbid();
            var claims = await db.Claims.AsNoTracking().ToListAsync();
            var open = claims.Where(c => c.IsOpen).ToList();
            var byOfficer = open.GroupBy(c => c.AssignedOfficerId ?? "unassigned").Select(grp => new
            {
                officer = grp.Key,
                open = grp.Count(),
                awaitingClaimant = grp.Count(c => c.Status == ClaimStatus.InfoRequested),
                oldestDays = grp.Max(c => (int)(DateTimeOffset.UtcNow - c.CreatedAt).TotalDays),
                closedLast30 = claims.Count(c => c.AssignedOfficerId == grp.Key && !c.IsOpen && c.UpdatedAt > DateTimeOffset.UtcNow.AddDays(-30)),
            });
            var byStatus = claims.GroupBy(c => c.Status).ToDictionary(x => x.Key.ToString(), x => x.Count());
            return Results.Ok(new { byOfficer, byStatus, unassigned = open.Count(c => c.AssignedOfficerId == null) });
        });

        g.MapGet("/exposure", async (HttpContext ctx, ClaimsDb db) =>
        {
            if (!CurrentUser.From(ctx).IsStaff) return Results.Forbid();
            var open = (await db.Claims.AsNoTracking().ToListAsync()).Where(c => c.IsOpen).ToList();
            return Results.Ok(new
            {
                total = open.Sum(c => c.OutstandingExposure),
                byMarket = open.GroupBy(c => c.Market).Select(x => new { market = x.Key, count = x.Count(), exposure = x.Sum(c => c.OutstandingExposure) }),
                byType = open.GroupBy(c => c.Type).Select(x => new { type = x.Key.ToString(), count = x.Count(), exposure = x.Sum(c => c.OutstandingExposure) }),
                unreserved = open.Count(c => c.ReserveAmount == null),
            });
        });
    }
}

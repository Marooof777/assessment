using Claims.Api.Data;
using Claims.Api.Domain;
using Claims.Api.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Endpoints;

public static class ClaimEndpoints
{
    public static void MapClaims(this WebApplication app)
    {
        var g = app.MapGroup("/api/claims").WithTags("Claims");

        g.MapPost("/", async (SubmitClaimRequest req, HttpContext ctx, ClaimsDb db) =>
        {
            var u = CurrentUser.From(ctx);
            if (u.Role != Role.Claimant) return Results.Forbid();
            if (req.AmountClaimed <= 0 || string.IsNullOrWhiteSpace(req.Description) || string.IsNullOrWhiteSpace(req.PolicyNumber))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["claim"] = ["Policy, description and a positive amount are required"] });
            if (req.IncidentDate > DateOnly.FromDateTime(DateTime.UtcNow))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["incidentDate"] = ["Incident date cannot be in the future"] });

            var count = await db.Claims.CountAsync();
            var c = new Claim
            {
                Reference = $"CLM-{DateTime.UtcNow:yyyy}-{count + 1:D5}",
                ClaimantId = u.Id, Type = req.Type, PolicyNumber = req.PolicyNumber, IncidentDate = req.IncidentDate,
                Description = req.Description, AmountClaimed = req.AmountClaimed, Market = req.Market,
            };
            c.History.Add(new ClaimEvent { ClaimId = c.Id, Type = "Submitted", ActorId = u.Id });
            db.Claims.Add(c);
            OutboxWriter.Enqueue(db, c, "ClaimSubmitted");
            await db.SaveChangesAsync();
            return Results.Created($"/api/claims/{c.Id}", Map.Detail(c));
        });

        // Claimants see their own claims; staff filter by status / assignee ("mine", "unassigned").
        g.MapGet("/", async (HttpContext ctx, ClaimsDb db, ClaimStatus? status, string? assignee) =>
        {
            var u = CurrentUser.From(ctx);
            var q = db.Claims.AsNoTracking().AsQueryable();
            if (u.Role == Role.Claimant) q = q.Where(c => c.ClaimantId == u.Id);
            else
            {
                if (assignee == "mine") q = q.Where(c => c.AssignedOfficerId == u.Id);
                else if (assignee == "unassigned") q = q.Where(c => c.AssignedOfficerId == null);
                else if (!string.IsNullOrEmpty(assignee)) q = q.Where(c => c.AssignedOfficerId == assignee);
            }
            if (status != null) q = q.Where(c => c.Status == status);
            var list = await q.ToListAsync();
            return list.OrderBy(c => c.CreatedAt).Select(Map.Summary); // oldest first = work queue order
        });

        g.MapGet("/{id:guid}", async (Guid id, HttpContext ctx, ClaimsDb db) =>
        {
            var u = CurrentUser.From(ctx);
            var c = await Load(db, id);
            if (c == null) return Results.NotFound();
            if (!u.IsStaff && c.ClaimantId != u.Id) return Results.NotFound(); // don't leak existence
            return Results.Ok(Map.Detail(c));
        });

        Action(g, "/{id:guid}/assign", "ClaimAssigned", (c, u, _) => ClaimWorkflow.Assign(c, u.Id), staff: true);
        Action(g, "/{id:guid}/reserve", "ReserveSet", (c, u, b) => ClaimWorkflow.SetReserve(c, u.Id, b.Amount), staff: true);
        Action(g, "/{id:guid}/approve", "ClaimApproved", (c, u, b) => ClaimWorkflow.Approve(c, u.Id, b.Amount, b.Reason), staff: true);
        Action(g, "/{id:guid}/settle", "ClaimSettled", (c, u, _) => ClaimWorkflow.Settle(c, u.Id), staff: true);
        ActionText(g, "/{id:guid}/request-info", "InfoRequested", (c, u, t) => ClaimWorkflow.RequestInfo(c, u.Id, t), staff: true);
        ActionText(g, "/{id:guid}/reject", "ClaimRejected", (c, u, t) => ClaimWorkflow.Reject(c, u.Id, t), staff: true);
        ActionText(g, "/{id:guid}/provide-info", "InfoProvided", (c, u, t) => ClaimWorkflow.ProvideInfo(c, u.Id, t), staff: false);
    }

    static Task<Claim?> Load(ClaimsDb db, Guid id) =>
        db.Claims.Include(c => c.History).Include(c => c.InfoRequests).FirstOrDefaultAsync(c => c.Id == id);

    static void Action(RouteGroupBuilder g, string path, string evt, Action<Claim, CurrentUser, AmountRequest> act, bool staff) =>
        g.MapPost(path, async (Guid id, AmountRequest? body, HttpContext ctx, ClaimsDb db) =>
            await Run(id, ctx, db, evt, staff, (c, u) => act(c, u, body ?? new AmountRequest(0, null))));

    static void ActionText(RouteGroupBuilder g, string path, string evt, Action<Claim, CurrentUser, string> act, bool staff) =>
        g.MapPost(path, async (Guid id, TextRequest body, HttpContext ctx, ClaimsDb db) =>
            await Run(id, ctx, db, evt, staff, (c, u) => act(c, u, body.Text)));

    static async Task<IResult> Run(Guid id, HttpContext ctx, ClaimsDb db, string evt, bool staff, Action<Claim, CurrentUser> act)
    {
        var u = CurrentUser.From(ctx);
        if (staff != u.IsStaff) return Results.Forbid();
        var c = await Load(db, id);
        if (c == null) return Results.NotFound();
        try { act(c, u); }
        catch (DomainException ex) { return Results.Problem(ex.Message, statusCode: 409); }
        OutboxWriter.Enqueue(db, c, evt);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return Results.Problem("Claim was changed by someone else; reload", statusCode: 409); }
        return Results.Ok(Map.Detail(c));
    }
}

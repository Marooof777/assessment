using Claims.Api.Domain;

namespace Claims.Api.Endpoints;

/// <summary>Demo identity from headers (X-User-Id, X-Role). In production this is a JWT from the
/// identity provider; the endpoint code only depends on this record, so swapping is localised.</summary>
public record CurrentUser(string Id, Role Role)
{
    public static CurrentUser From(HttpContext ctx)
    {
        var id = ctx.Request.Headers["X-User-Id"].FirstOrDefault();
        var roleRaw = ctx.Request.Headers["X-Role"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(id) || !Enum.TryParse<Role>(roleRaw, true, out var role))
            throw new UnauthorizedAccessException("X-User-Id and X-Role headers are required");
        return new CurrentUser(id, role);
    }
    public bool IsStaff => Role is Role.Officer or Role.Manager;
}

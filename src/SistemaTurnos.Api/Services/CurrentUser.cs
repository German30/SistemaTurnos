using System.Security.Claims;
using SistemaTurnos.Api.Common;
using SistemaTurnos.Api.Domain;

namespace SistemaTurnos.Api.Services;

public interface ICurrentUser
{
    int? Id { get; }
    StaffRole? Role { get; }
    int? ClinicId { get; }
    bool IsAuthenticated { get; }

    /// <summary>Identificador único del token actual (claim <c>jti</c>).</summary>
    string? Jti { get; }
    DateTimeOffset? TokenIssuedAt { get; }
    DateTimeOffset? TokenExpiresAt { get; }
}

public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;

    public int? Id => int.TryParse(Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public StaffRole? Role =>
        Enum.TryParse<StaffRole>(Principal?.FindFirstValue(ClaimTypes.Role), out var r) ? r : null;

    public int? ClinicId =>
        int.TryParse(Principal?.FindFirstValue("clinic_id"), out var c) ? c : null;

    public string? Jti => Principal?.FindFirstValue("jti");

    public DateTimeOffset? TokenIssuedAt => ClaimTimes.Parse(Principal?.FindFirstValue("iat"));

    public DateTimeOffset? TokenExpiresAt => ClaimTimes.Parse(Principal?.FindFirstValue("exp"));
}

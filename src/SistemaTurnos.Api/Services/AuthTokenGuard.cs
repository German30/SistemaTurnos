using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SistemaTurnos.Api.Common;
using SistemaTurnos.Api.Data;

namespace SistemaTurnos.Api.Services;

/// <summary>Claves de caché relacionadas con autenticación.</summary>
public static class AuthCache
{
    public static string User(int id) => $"authuser:{id}";
}

/// <summary>
/// Se ejecuta después de validar la firma del JWT. Rechaza el token si fue revocado
/// (logout), si el usuario está inactivo, o si se emitió antes del corte
/// <c>TokensValidFrom</c> (logout-all / cambio de contraseña / baja).
/// </summary>
public interface IAuthTokenGuard
{
    Task<bool> IsValidAsync(ClaimsPrincipal principal, CancellationToken ct);
}

public sealed class AuthTokenGuard(ApplicationDbContext db, IMemoryCache cache) : IAuthTokenGuard
{
    private sealed record Snapshot(bool IsActive, DateTime? TokensValidFrom);

    public async Task<bool> IsValidAsync(ClaimsPrincipal principal, CancellationToken ct)
    {
        var jti = principal.FindFirstValue("jti");
        if (!string.IsNullOrEmpty(jti)
            && await db.RevokedTokens.AsNoTracking().AnyAsync(t => t.Jti == jti, ct))
            return false;

        if (!int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return false;

        var snap = await cache.GetOrCreateAsync(AuthCache.User(userId), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30);
            return await db.StaffUsers.AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new Snapshot(u.IsActive, u.TokensValidFrom))
                .FirstOrDefaultAsync(ct);
        });

        if (snap is null || !snap.IsActive)
            return false;

        var issued = ClaimTimes.Parse(principal.FindFirstValue("iat"))
                     ?? ClaimTimes.Parse(principal.FindFirstValue("nbf"));
        if (snap.TokensValidFrom is { } cutoff
            && issued is { } issuedAt
            && issuedAt.UtcDateTime < cutoff.AddSeconds(-1))
            return false;

        return true;
    }
}

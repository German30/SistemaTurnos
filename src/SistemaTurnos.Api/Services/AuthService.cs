using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SistemaTurnos.Api.Common;
using SistemaTurnos.Api.Contracts;
using SistemaTurnos.Api.Data;
using SistemaTurnos.Api.Domain;
using SistemaTurnos.Api.Domain.Entities;

namespace SistemaTurnos.Api.Services;

public interface IAuthService
{
    Task<AuthResponse> LoginAsync(LoginRequest req, CancellationToken ct);
    Task<StaffProfileResponse> RegisterAsync(RegisterStaffRequest req, CancellationToken ct);
    Task<StaffProfileResponse> MeAsync(CancellationToken ct);

    /// <summary>Cierra la sesión actual: revoca el token en uso (por su <c>jti</c>).</summary>
    Task LogoutAsync(CancellationToken ct);

    /// <summary>Cierra todas las sesiones del usuario: invalida cualquier token emitido hasta ahora.</summary>
    Task LogoutAllAsync(CancellationToken ct);

    /// <summary>Cambia la contraseña propia y cierra todas las sesiones.</summary>
    Task ChangePasswordAsync(ChangePasswordRequest req, CancellationToken ct);
}

public sealed class AuthService(
    ApplicationDbContext db,
    IPasswordHasher hasher,
    IJwtTokenService tokens,
    ICurrentUser currentUser,
    TimeProvider clock,
    IMemoryCache cache,
    ILogger<AuthService> logger) : IAuthService
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    public async Task<AuthResponse> LoginAsync(LoginRequest req, CancellationToken ct)
    {
        var user = await db.StaffUsers.FirstOrDefaultAsync(u => u.Email == req.Email, ct);
        if (user is null || !user.IsActive || !hasher.Verify(req.Password, user.PasswordHash))
            throw DomainException.Validation("Credenciales inválidas.");

        var (token, expiresAt) = tokens.Issue(user);
        return new AuthResponse(token, expiresAt, user.ToProfile());
    }

    public async Task<StaffProfileResponse> RegisterAsync(RegisterStaffRequest req, CancellationToken ct)
    {
        // Bootstrap: si no hay ningún usuario, se permite crear el primero sin token
        // y se fuerza rol Admin. A partir de ahí, solo un Admin puede dar de alta usuarios.
        var isBootstrap = !await db.StaffUsers.AnyAsync(ct);
        if (!isBootstrap && currentUser.Role != StaffRole.Admin)
            throw DomainException.Forbidden("Solo un administrador puede dar de alta usuarios.");

        var email = req.Email.Trim().ToLowerInvariant();
        if (await db.StaffUsers.AnyAsync(u => u.Email == email, ct))
            throw DomainException.Conflict("Ya existe un usuario con ese email.");

        if (req.ClinicId is { } clinicId && !await db.Clinics.AnyAsync(c => c.Id == clinicId, ct))
            throw DomainException.Validation("La sede indicada no existe.");

        var user = new StaffUser
        {
            FullName = req.FullName.Trim(),
            Email = email,
            PasswordHash = hasher.Hash(req.Password),
            Role = isBootstrap ? StaffRole.Admin : req.Role,
            ClinicId = req.ClinicId,
            IsActive = true,
            CreatedAt = clock.GetUtcNow().UtcDateTime
        };
        db.StaffUsers.Add(user);
        await db.SaveChangesAsync(ct);

        if (isBootstrap)
            logger.LogWarning("Administrador inicial creado por bootstrap: {Email}", email);

        return user.ToProfile();
    }

    public async Task<StaffProfileResponse> MeAsync(CancellationToken ct)
    {
        var id = currentUser.Id ?? throw DomainException.Validation("Token sin identidad.");
        var user = await db.StaffUsers.FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw DomainException.NotFound("Usuario no encontrado.");
        return user.ToProfile();
    }

    public async Task LogoutAsync(CancellationToken ct)
    {
        var jti = currentUser.Jti;
        var userId = currentUser.Id;
        if (string.IsNullOrEmpty(jti) || userId is null)
            return; // token sin jti/identidad: nada que revocar

        // Purga los revocados ya expirados y agrega el token actual.
        await db.RevokedTokens.Where(t => t.ExpiresAt < Now).ExecuteDeleteAsync(ct);

        if (!await db.RevokedTokens.AnyAsync(t => t.Jti == jti, ct))
        {
            db.RevokedTokens.Add(new RevokedToken
            {
                Jti = jti,
                StaffUserId = userId.Value,
                ExpiresAt = currentUser.TokenExpiresAt?.UtcDateTime ?? Now.AddHours(24),
                RevokedAt = Now
            });
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task LogoutAllAsync(CancellationToken ct)
    {
        var user = await LoadCurrentUserAsync(ct);
        user.TokensValidFrom = Now;
        await db.SaveChangesAsync(ct);
        cache.Remove(AuthCache.User(user.Id));
    }

    public async Task ChangePasswordAsync(ChangePasswordRequest req, CancellationToken ct)
    {
        var user = await LoadCurrentUserAsync(ct);
        if (!hasher.Verify(req.CurrentPassword, user.PasswordHash))
            throw DomainException.Validation("La contraseña actual no es correcta.");

        user.PasswordHash = hasher.Hash(req.NewPassword);
        user.TokensValidFrom = Now; // fuerza re-login en todas las sesiones
        await db.SaveChangesAsync(ct);
        cache.Remove(AuthCache.User(user.Id));
    }

    private async Task<StaffUser> LoadCurrentUserAsync(CancellationToken ct)
    {
        var id = currentUser.Id ?? throw DomainException.Validation("Token sin identidad.");
        return await db.StaffUsers.FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw DomainException.NotFound("Usuario no encontrado.");
    }
}

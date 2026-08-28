using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SistemaTurnos.Api.Common;
using SistemaTurnos.Api.Contracts;
using SistemaTurnos.Api.Data;
using SistemaTurnos.Api.Services;

namespace SistemaTurnos.Api.Controllers;

/// <summary>Gestión del personal (RBAC). Solo administradores.</summary>
[ApiController]
[Route("api/staff")]
[Authorize(Roles = Roles.Admin)]
public sealed class StaffController(
    ApplicationDbContext db,
    IPasswordHasher hasher,
    ICurrentUser currentUser,
    IMemoryCache cache,
    TimeProvider clock) : ControllerBase
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    [HttpGet]
    public async Task<PagedResult<StaffProfileResponse>> List([FromQuery] StaffListQuery query, CancellationToken ct)
    {
        var q = db.StaffUsers.AsNoTracking().AsQueryable();

        if (query.Role is { } role) q = q.Where(u => u.Role == role);
        if (query.ClinicId is { } clinicId) q = q.Where(u => u.ClinicId == clinicId);
        if (query.Active is { } active) q = q.Where(u => u.IsActive == active);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(u => u.FullName.Contains(term) || u.Email.Contains(term));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(u => u.FullName)
            .Skip(query.Skip).Take(query.PageSize).ToListAsync(ct);

        return new PagedResult<StaffProfileResponse>(
            items.Select(Mappings.ToProfile).ToList(), query.Page, query.PageSize, total);
    }

    [HttpGet("{id:int}")]
    public async Task<StaffProfileResponse> Get(int id, CancellationToken ct) =>
        (await db.StaffUsers.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct)
         ?? throw DomainException.NotFound("Usuario no encontrado.")).ToProfile();

    /// <summary>Da de baja al usuario y cierra sus sesiones activas.</summary>
    [HttpPost("{id:int}/deactivate")]
    public async Task<StaffProfileResponse> Deactivate(int id, CancellationToken ct)
    {
        if (id == currentUser.Id)
            throw DomainException.Forbidden("No podés desactivar tu propio usuario.");

        var user = await Load(id, ct);
        user.IsActive = false;
        user.TokensValidFrom = Now;
        await Save(user, ct);
        return user.ToProfile();
    }

    [HttpPost("{id:int}/activate")]
    public async Task<StaffProfileResponse> Activate(int id, CancellationToken ct)
    {
        var user = await Load(id, ct);
        user.IsActive = true;
        await Save(user, ct);
        return user.ToProfile();
    }

    /// <summary>Cambia rol y/o sede. Fuerza re-login para refrescar los claims.</summary>
    [HttpPut("{id:int}/role")]
    public async Task<StaffProfileResponse> UpdateRole(int id, UpdateStaffRoleRequest request, CancellationToken ct)
    {
        if (request.ClinicId is { } clinicId && !await db.Clinics.AnyAsync(c => c.Id == clinicId, ct))
            throw DomainException.Validation("La sede indicada no existe.");

        var user = await Load(id, ct);
        user.Role = request.Role;
        user.ClinicId = request.ClinicId;
        user.TokensValidFrom = Now;
        await Save(user, ct);
        return user.ToProfile();
    }

    /// <summary>Restablece la contraseña de un usuario y cierra sus sesiones.</summary>
    [HttpPost("{id:int}/reset-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResetPassword(int id, ResetPasswordRequest request, CancellationToken ct)
    {
        var user = await Load(id, ct);
        user.PasswordHash = hasher.Hash(request.NewPassword);
        user.TokensValidFrom = Now;
        await Save(user, ct);
        return NoContent();
    }

    private async Task<Domain.Entities.StaffUser> Load(int id, CancellationToken ct) =>
        await db.StaffUsers.FirstOrDefaultAsync(u => u.Id == id, ct)
        ?? throw DomainException.NotFound("Usuario no encontrado.");

    private async Task Save(Domain.Entities.StaffUser user, CancellationToken ct)
    {
        await db.SaveChangesAsync(ct);
        cache.Remove(AuthCache.User(user.Id));
    }
}

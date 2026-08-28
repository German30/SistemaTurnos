using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaTurnos.Api.Common;
using SistemaTurnos.Api.Contracts;
using SistemaTurnos.Api.Data;
using SistemaTurnos.Api.Domain;
using SistemaTurnos.Api.Domain.Entities;

namespace SistemaTurnos.Api.Controllers;

[ApiController]
[Route("api/service-points")]
[Authorize(Roles = Roles.AnyStaff)]
public sealed class ServicePointsController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<ServicePointResponse> Get(int id, CancellationToken ct) =>
        (await db.ServicePoints.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct)
         ?? throw DomainException.NotFound("Puesto no encontrado.")).ToResponse();

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<ServicePointResponse>> Create(ServicePointRequest request, CancellationToken ct)
    {
        if (!await db.Departments.AnyAsync(d => d.Id == request.DepartmentId, ct))
            throw DomainException.Validation("El área indicada no existe.");
        var point = new ServicePoint
        {
            DepartmentId = request.DepartmentId,
            Name = request.Name.Trim(),
            IsActive = request.IsActive,
            Status = ServicePointStatus.Closed
        };
        db.ServicePoints.Add(point);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = point.Id }, point.ToResponse());
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ServicePointResponse> Update(int id, ServicePointRequest request, CancellationToken ct)
    {
        var point = await db.ServicePoints.FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw DomainException.NotFound("Puesto no encontrado.");
        point.Name = request.Name.Trim();
        point.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct);
        return point.ToResponse();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var point = await db.ServicePoints.FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw DomainException.NotFound("Puesto no encontrado.");
        db.ServicePoints.Remove(point);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>Toma el puesto y lo deja operativo (RF-05).</summary>
    [HttpPost("{id:int}/open")]
    [Authorize(Roles = Roles.ClinicalStaff + "," + Roles.Reception)]
    public Task<ServicePointResponse> Open(int id, AssignStaffRequest request, CancellationToken ct) =>
        SetStatus(id, ServicePointStatus.Open, request.StaffUserId, ct);

    /// <summary>Pausa / break del profesional (RF-05).</summary>
    [HttpPost("{id:int}/pause")]
    [Authorize(Roles = Roles.ClinicalStaff + "," + Roles.Reception)]
    public Task<ServicePointResponse> Pause(int id, CancellationToken ct) =>
        SetStatus(id, ServicePointStatus.Paused, null, ct);

    [HttpPost("{id:int}/close")]
    [Authorize(Roles = Roles.ClinicalStaff + "," + Roles.Reception)]
    public Task<ServicePointResponse> Close(int id, CancellationToken ct) =>
        SetStatus(id, ServicePointStatus.Closed, null, ct);

    private async Task<ServicePointResponse> SetStatus(
        int id, ServicePointStatus status, int? staffUserId, CancellationToken ct)
    {
        var point = await db.ServicePoints.FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw DomainException.NotFound("Puesto no encontrado.");

        if (staffUserId is { } uid && !await db.StaffUsers.AnyAsync(u => u.Id == uid, ct))
            throw DomainException.Validation("El usuario indicado no existe.");

        point.Status = status;
        if (status == ServicePointStatus.Open) point.CurrentStaffUserId = staffUserId;
        if (status == ServicePointStatus.Closed) point.CurrentStaffUserId = null;
        await db.SaveChangesAsync(ct);
        return point.ToResponse();
    }
}

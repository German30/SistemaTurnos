using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaTurnos.Api.Common;
using SistemaTurnos.Api.Contracts;
using SistemaTurnos.Api.Data;
using SistemaTurnos.Api.Domain.Entities;

namespace SistemaTurnos.Api.Controllers;

[ApiController]
[Route("api/departments")]
[Authorize(Roles = Roles.AnyStaff)]
public sealed class DepartmentsController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<DepartmentResponse>> List([FromQuery] int? clinicId, CancellationToken ct)
    {
        var q = db.Departments.AsNoTracking().AsQueryable();
        if (clinicId is { } c) q = q.Where(d => d.ClinicId == c);
        return (await q.OrderBy(d => d.Name).ToListAsync(ct)).Select(Mappings.ToResponse).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<DepartmentResponse> Get(int id, CancellationToken ct) =>
        (await db.Departments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id, ct)
         ?? throw DomainException.NotFound("Área no encontrada.")).ToResponse();

    [HttpGet("{id:int}/service-points")]
    public async Task<IReadOnlyList<ServicePointResponse>> ServicePoints(int id, CancellationToken ct) =>
        (await db.ServicePoints.AsNoTracking().Where(s => s.DepartmentId == id)
            .OrderBy(s => s.Name).ToListAsync(ct))
        .Select(Mappings.ToResponse).ToList();

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<DepartmentResponse>> Create(DepartmentRequest request, CancellationToken ct)
    {
        if (!await db.Clinics.AnyAsync(c => c.Id == request.ClinicId, ct))
            throw DomainException.Validation("La sede indicada no existe.");
        var prefix = request.CodePrefix.Trim().ToUpperInvariant();
        if (await db.Departments.AnyAsync(d => d.ClinicId == request.ClinicId && d.CodePrefix == prefix, ct))
            throw DomainException.Conflict($"Ya existe un área con el prefijo '{prefix}' en esta sede.");

        var dept = new Department
        {
            ClinicId = request.ClinicId,
            Name = request.Name.Trim(),
            CodePrefix = prefix,
            Kind = request.Kind,
            DefaultServiceMinutes = request.DefaultServiceMinutes,
            CreatedAt = DateTime.UtcNow
        };
        db.Departments.Add(dept);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = dept.Id }, dept.ToResponse());
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<DepartmentResponse> Update(int id, DepartmentRequest request, CancellationToken ct)
    {
        var dept = await db.Departments.FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw DomainException.NotFound("Área no encontrada.");
        dept.Name = request.Name.Trim();
        dept.CodePrefix = request.CodePrefix.Trim().ToUpperInvariant();
        dept.Kind = request.Kind;
        dept.DefaultServiceMinutes = request.DefaultServiceMinutes;
        await db.SaveChangesAsync(ct);
        return dept.ToResponse();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var dept = await db.Departments.FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw DomainException.NotFound("Área no encontrada.");
        db.Departments.Remove(dept);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaTurnos.Api.Common;
using SistemaTurnos.Api.Contracts;
using SistemaTurnos.Api.Data;
using SistemaTurnos.Api.Domain.Entities;

namespace SistemaTurnos.Api.Controllers;

[ApiController]
[Route("api/clinics")]
[Authorize(Roles = Roles.AnyStaff)]
public sealed class ClinicsController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<ClinicResponse>> List(CancellationToken ct) =>
        (await db.Clinics.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct))
        .Select(Mappings.ToResponse).ToList();

    [HttpGet("{id:int}")]
    public async Task<ClinicResponse> Get(int id, CancellationToken ct) =>
        (await db.Clinics.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct)
         ?? throw DomainException.NotFound("Sede no encontrada.")).ToResponse();

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<ClinicResponse>> Create(ClinicRequest request, CancellationToken ct)
    {
        var clinic = new Clinic { Name = request.Name.Trim(), Address = request.Address, CreatedAt = DateTime.UtcNow };
        db.Clinics.Add(clinic);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = clinic.Id }, clinic.ToResponse());
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ClinicResponse> Update(int id, ClinicRequest request, CancellationToken ct)
    {
        var clinic = await db.Clinics.FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw DomainException.NotFound("Sede no encontrada.");
        clinic.Name = request.Name.Trim();
        clinic.Address = request.Address;
        await db.SaveChangesAsync(ct);
        return clinic.ToResponse();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var clinic = await db.Clinics.FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw DomainException.NotFound("Sede no encontrada.");
        db.Clinics.Remove(clinic);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("{clinicId:int}/departments")]
    public async Task<IReadOnlyList<DepartmentResponse>> Departments(int clinicId, CancellationToken ct) =>
        (await db.Departments.AsNoTracking()
            .Where(d => d.ClinicId == clinicId)
            .OrderBy(d => d.Name).ToListAsync(ct))
        .Select(Mappings.ToResponse).ToList();
}

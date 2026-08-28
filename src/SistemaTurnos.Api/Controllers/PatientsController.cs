using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaTurnos.Api.Common;
using SistemaTurnos.Api.Contracts;
using SistemaTurnos.Api.Data;
using SistemaTurnos.Api.Domain.Entities;

namespace SistemaTurnos.Api.Controllers;

[ApiController]
[Route("api/patients")]
[Authorize(Roles = Roles.FrontDesk + "," + Roles.Doctor)]
public sealed class PatientsController(ApplicationDbContext db) : ControllerBase
{
    /// <summary>Búsqueda de pacientes por documento o nombre (RF-01).</summary>
    [HttpGet]
    public async Task<PagedResult<PatientResponse>> Search(
        [FromQuery] string? query, [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default)
    {
        var pageQuery = new PageQuery { Page = page, PageSize = pageSize };
        var q = db.Patients.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            q = q.Where(p => p.DocumentId.Contains(term)
                             || p.FirstName.Contains(term)
                             || p.LastName.Contains(term));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(p => p.LastName).ThenBy(p => p.FirstName)
            .Skip(pageQuery.Skip).Take(pageQuery.PageSize).ToListAsync(ct);

        return new PagedResult<PatientResponse>(
            items.Select(Mappings.ToResponse).ToList(), pageQuery.Page, pageQuery.PageSize, total);
    }

    [HttpGet("{id:int}")]
    public async Task<PatientResponse> Get(int id, CancellationToken ct) =>
        (await db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct)
         ?? throw DomainException.NotFound("Paciente no encontrado.")).ToResponse();

    [HttpGet("by-document/{documentId}")]
    public async Task<PatientResponse> GetByDocument(string documentId, CancellationToken ct) =>
        (await db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.DocumentId == documentId, ct)
         ?? throw DomainException.NotFound("Paciente no encontrado.")).ToResponse();

    [HttpPost]
    public async Task<ActionResult<PatientResponse>> Create(PatientRequest request, CancellationToken ct)
    {
        if (await db.Patients.AnyAsync(p => p.DocumentId == request.DocumentId, ct))
            throw DomainException.Conflict("Ya existe un paciente con ese documento.");

        var patient = new Patient
        {
            DocumentId = request.DocumentId.Trim(),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Phone = request.Phone,
            Email = request.Email,
            IsPriority = request.IsPriority,
            CreatedAt = DateTime.UtcNow
        };
        db.Patients.Add(patient);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = patient.Id }, patient.ToResponse());
    }

    [HttpPut("{id:int}")]
    public async Task<PatientResponse> Update(int id, PatientRequest request, CancellationToken ct)
    {
        var patient = await db.Patients.FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw DomainException.NotFound("Paciente no encontrado.");

        if (patient.DocumentId != request.DocumentId
            && await db.Patients.AnyAsync(p => p.DocumentId == request.DocumentId, ct))
            throw DomainException.Conflict("Ya existe un paciente con ese documento.");

        patient.DocumentId = request.DocumentId.Trim();
        patient.FirstName = request.FirstName.Trim();
        patient.LastName = request.LastName.Trim();
        patient.Phone = request.Phone;
        patient.Email = request.Email;
        patient.IsPriority = request.IsPriority;
        await db.SaveChangesAsync(ct);
        return patient.ToResponse();
    }
}

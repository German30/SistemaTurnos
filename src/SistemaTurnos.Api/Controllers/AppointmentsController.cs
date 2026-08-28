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
[Route("api/appointments")]
[Authorize(Roles = Roles.FrontDesk)]
public sealed class AppointmentsController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<AppointmentResponse> Get(int id, CancellationToken ct) =>
        (await db.Appointments.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, ct)
         ?? throw DomainException.NotFound("Cita no encontrada.")).ToResponse();

    /// <summary>Resuelve la cita a partir del código embebido en el QR (CU-01).</summary>
    [HttpGet("by-code/{code}")]
    public async Task<AppointmentResponse> GetByCode(string code, CancellationToken ct) =>
        (await db.Appointments.AsNoTracking().FirstOrDefaultAsync(a => a.Code == code, ct)
         ?? throw DomainException.NotFound("Cita no encontrada.")).ToResponse();

    [HttpGet]
    public async Task<IReadOnlyList<AppointmentResponse>> ForDay(
        [FromQuery] int? patientId, [FromQuery] DateOnly? date, CancellationToken ct)
    {
        var q = db.Appointments.AsNoTracking().AsQueryable();
        if (patientId is { } pid) q = q.Where(a => a.PatientId == pid);
        if (date is { } d)
        {
            var from = d.ToDateTime(TimeOnly.MinValue);
            q = q.Where(a => a.ScheduledAt >= from && a.ScheduledAt < from.AddDays(1));
        }
        return (await q.OrderBy(a => a.ScheduledAt).ToListAsync(ct)).Select(Mappings.ToResponse).ToList();
    }

    [HttpPost]
    public async Task<ActionResult<AppointmentResponse>> Create(AppointmentRequest request, CancellationToken ct)
    {
        if (!await db.Patients.AnyAsync(p => p.Id == request.PatientId, ct))
            throw DomainException.Validation("El paciente indicado no existe.");
        var dept = await db.Departments.FirstOrDefaultAsync(d => d.Id == request.DepartmentId, ct)
            ?? throw DomainException.Validation("El área indicada no existe.");
        if (dept.ClinicId != request.ClinicId)
            throw DomainException.Validation("El área no pertenece a la sede indicada.");

        var appointment = new Appointment
        {
            ClinicId = request.ClinicId,
            PatientId = request.PatientId,
            DepartmentId = request.DepartmentId,
            ScheduledAt = request.ScheduledAt,
            Code = Guid.NewGuid().ToString("N")[..12].ToUpperInvariant(),
            Status = AppointmentStatus.Scheduled,
            CreatedAt = DateTime.UtcNow
        };
        db.Appointments.Add(appointment);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = appointment.Id }, appointment.ToResponse());
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<AppointmentResponse> Cancel(int id, CancellationToken ct)
    {
        var appointment = await db.Appointments.FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw DomainException.NotFound("Cita no encontrada.");
        if (appointment.Status != AppointmentStatus.Scheduled)
            throw DomainException.Conflict($"La cita está {appointment.Status}.");
        appointment.Status = AppointmentStatus.Cancelled;
        await db.SaveChangesAsync(ct);
        return appointment.ToResponse();
    }
}

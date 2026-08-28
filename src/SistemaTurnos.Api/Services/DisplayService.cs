using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SistemaTurnos.Api.Common;
using SistemaTurnos.Api.Contracts;
using SistemaTurnos.Api.Data;
using SistemaTurnos.Api.Domain;

namespace SistemaTurnos.Api.Services;

/// <summary>Datos para pantallas de sala de espera y tableros de sede (RF-04, RNF privacidad).</summary>
public interface IDisplayService
{
    Task<WaitingRoomResponse> WaitingRoomAsync(int departmentId, CancellationToken ct);
    Task<ClinicSummaryResponse> ClinicSummaryAsync(int clinicId, CancellationToken ct);
}

public sealed class DisplayService(
    ApplicationDbContext db,
    IOptions<DisplayOptions> options,
    TimeProvider clock) : IDisplayService
{
    private readonly DisplayOptions _o = options.Value;

    public async Task<WaitingRoomResponse> WaitingRoomAsync(int departmentId, CancellationToken ct)
    {
        var dept = await db.Departments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == departmentId, ct)
            ?? throw DomainException.NotFound("Área no encontrada.");

        var journeys = await db.TicketJourneys
            .Include(j => j.Ticket).ThenInclude(t => t.Patient)
            .Include(j => j.ServicePoint)
            .AsNoTracking()
            .Where(j => j.DepartmentId == departmentId)
            .ToListAsync(ct);

        var nowServing = journeys
            .Where(j => j.Status is JourneyStatus.Called or JourneyStatus.InProgress)
            .OrderByDescending(j => j.CalledAt)
            .Select(j => new NowServingItem(
                j.DisplayCode, j.ServicePoint?.Name ?? "-", j.Ticket.Patient.MaskedName,
                j.CalledAt ?? j.CreatedAt))
            .ToList();

        var lastCalls = journeys
            .Where(j => j.CalledAt is not null)
            .OrderByDescending(j => j.CalledAt)
            .Take(_o.LastCallsCount)
            .Select(j => new NowServingItem(
                j.DisplayCode, j.ServicePoint?.Name ?? "-", j.Ticket.Patient.MaskedName, j.CalledAt!.Value))
            .ToList();

        var waiting = journeys.Count(j => j.Status == JourneyStatus.Pending);

        return new WaitingRoomResponse(
            dept.Id, dept.Name, nowServing, lastCalls, waiting, _o.Voice, _o.Volume, _o.Locale);
    }

    public async Task<ClinicSummaryResponse> ClinicSummaryAsync(int clinicId, CancellationToken ct)
    {
        var clinic = await db.Clinics.AsNoTracking().FirstOrDefaultAsync(c => c.Id == clinicId, ct)
            ?? throw DomainException.NotFound("Sede no encontrada.");

        var departments = await db.Departments.AsNoTracking()
            .Where(d => d.ClinicId == clinicId).OrderBy(d => d.Name).ToListAsync(ct);

        var deptIds = departments.Select(d => d.Id).ToList();
        var journeys = await db.TicketJourneys.AsNoTracking()
            .Where(j => deptIds.Contains(j.DepartmentId))
            .Select(j => new { j.DepartmentId, j.Status, j.CalledAt, j.DisplayCode })
            .ToListAsync(ct);

        var items = departments.Select(d =>
        {
            var group = journeys.Where(j => j.DepartmentId == d.Id).ToList();
            var lastCalled = group.Where(j => j.CalledAt is not null)
                .OrderByDescending(j => j.CalledAt).FirstOrDefault();
            return new ClinicSummaryItem(
                d.Id, d.Name, d.CodePrefix,
                group.Count(j => j.Status == JourneyStatus.Pending),
                group.Count(j => j.Status is JourneyStatus.Called or JourneyStatus.InProgress),
                lastCalled?.DisplayCode);
        }).ToList();

        return new ClinicSummaryResponse(clinic.Id, clinic.Name, clock.GetUtcNow().UtcDateTime, items);
    }
}

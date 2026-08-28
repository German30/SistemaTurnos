using Microsoft.EntityFrameworkCore;
using SistemaTurnos.Api.Common;
using SistemaTurnos.Api.Contracts;
using SistemaTurnos.Api.Data;
using SistemaTurnos.Api.Domain;
using SistemaTurnos.Api.Domain.Entities;

namespace SistemaTurnos.Api.Services;

/// <summary>Doble cola de farmacia (RF-06): preparación de receta y receta lista para recoger.</summary>
public interface IPharmacyService
{
    Task<TicketJourneyResponse> MarkPreparingAsync(long journeyId, CancellationToken ct);
    Task<TicketJourneyResponse> MarkReadyAsync(long journeyId, CancellationToken ct);
    Task<TicketJourneyResponse> MarkDeliveredAsync(long journeyId, CancellationToken ct);
    Task<IReadOnlyList<PharmacyQueueItemResponse>> InternalQueueAsync(int departmentId, CancellationToken ct);
    Task<IReadOnlyList<PharmacyQueueItemResponse>> PublicQueueAsync(int departmentId, CancellationToken ct);
}

public sealed class PharmacyService(
    ApplicationDbContext db,
    IRealtimeNotifier realtime,
    ICurrentUser currentUser,
    TimeProvider clock) : IPharmacyService
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<TicketJourneyResponse> MarkPreparingAsync(long journeyId, CancellationToken ct)
    {
        var journey = await LoadAsync(journeyId, ct);
        EnsurePharmacy(journey);
        if (journey.IsTerminal) throw DomainException.Conflict($"La etapa ya está {journey.Status}.");

        journey.PharmacyStage = PharmacyStage.Preparing;
        journey.Status = JourneyStatus.InProgress;
        journey.StartedAt ??= Now;
        journey.StaffUserId ??= currentUser.Id;
        journey.Ticket.Status = TicketStatus.InProgress;

        await db.SaveChangesAsync(ct);
        await realtime.PublishAsync("PharmacyPreparing", journey.Ticket, journey, ct);
        await realtime.QueueChangedAsync(journey.Ticket.ClinicId, journey.DepartmentId, ct);
        return journey.ToResponse();
    }

    public async Task<TicketJourneyResponse> MarkReadyAsync(long journeyId, CancellationToken ct)
    {
        var journey = await LoadAsync(journeyId, ct);
        EnsurePharmacy(journey);
        if (journey.IsTerminal) throw DomainException.Conflict($"La etapa ya está {journey.Status}.");

        journey.PharmacyStage = PharmacyStage.Ready;
        journey.Status = JourneyStatus.InProgress;
        journey.StartedAt ??= Now;

        await db.SaveChangesAsync(ct);
        await realtime.PublishAsync("PharmacyReady", journey.Ticket, journey, ct);
        await realtime.QueueChangedAsync(journey.Ticket.ClinicId, journey.DepartmentId, ct);
        return journey.ToResponse();
    }

    public async Task<TicketJourneyResponse> MarkDeliveredAsync(long journeyId, CancellationToken ct)
    {
        var journey = await LoadAsync(journeyId, ct);
        EnsurePharmacy(journey);
        if (journey.IsTerminal) throw DomainException.Conflict($"La etapa ya está {journey.Status}.");

        journey.PharmacyStage = PharmacyStage.Delivered;
        journey.Status = JourneyStatus.Completed;
        journey.EndedAt = Now;

        if (!journey.Ticket.Journey.Any(j => j.Id != journey.Id && !j.IsTerminal))
        {
            journey.Ticket.Status = TicketStatus.Completed;
            journey.Ticket.ClosedAt = Now;
        }

        await db.SaveChangesAsync(ct);
        await realtime.PublishAsync("PharmacyDelivered", journey.Ticket, journey, ct);
        await realtime.QueueChangedAsync(journey.Ticket.ClinicId, journey.DepartmentId, ct);
        return journey.ToResponse();
    }

    public Task<IReadOnlyList<PharmacyQueueItemResponse>> InternalQueueAsync(int departmentId, CancellationToken ct) =>
        QueryAsync(departmentId, includeReady: true, onlyReady: false, ct);

    public Task<IReadOnlyList<PharmacyQueueItemResponse>> PublicQueueAsync(int departmentId, CancellationToken ct) =>
        QueryAsync(departmentId, includeReady: true, onlyReady: true, ct);

    private async Task<IReadOnlyList<PharmacyQueueItemResponse>> QueryAsync(
        int departmentId, bool includeReady, bool onlyReady, CancellationToken ct)
    {
        var dept = await db.Departments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == departmentId, ct)
            ?? throw DomainException.NotFound("Área no encontrada.");
        if (dept.Kind != DepartmentKind.Pharmacy)
            throw DomainException.Validation("El área indicada no es una farmacia.");

        var q = db.TicketJourneys
            .Include(j => j.Ticket).ThenInclude(t => t.Patient)
            .AsNoTracking()
            .Where(j => j.DepartmentId == departmentId && !(j.Status == JourneyStatus.Completed
                        || j.Status == JourneyStatus.Absent || j.Status == JourneyStatus.Skipped));

        q = onlyReady
            ? q.Where(j => j.PharmacyStage == PharmacyStage.Ready)
            : q.Where(j => j.PharmacyStage == PharmacyStage.None || j.PharmacyStage == PharmacyStage.Preparing
                          || (includeReady && j.PharmacyStage == PharmacyStage.Ready));

        var now = Now;
        var rows = await q.OrderByDescending(j => j.Priority).ThenBy(j => j.CreatedAt).ToListAsync(ct);

        return rows.Select(j => new PharmacyQueueItemResponse(
            JourneyId: j.Id,
            TicketId: j.TicketId,
            DisplayCode: j.DisplayCode,
            MaskedPatient: j.Ticket.Patient.MaskedName,
            Stage: j.PharmacyStage,
            Priority: j.Priority,
            WaitedMinutes: (int)Math.Max(0, (now - j.CreatedAt).TotalMinutes),
            CreatedAt: j.CreatedAt)).ToList();
    }

    private static void EnsurePharmacy(TicketJourney journey)
    {
        if (journey.Department.Kind != DepartmentKind.Pharmacy)
            throw DomainException.Validation("La etapa no corresponde a un área de farmacia.");
    }

    private async Task<TicketJourney> LoadAsync(long journeyId, CancellationToken ct) =>
        await db.TicketJourneys
            .Include(j => j.Department)
            .Include(j => j.ServicePoint)
            .Include(j => j.Ticket).ThenInclude(t => t.Patient)
            .Include(j => j.Ticket).ThenInclude(t => t.Journey)
            .FirstOrDefaultAsync(j => j.Id == journeyId, ct)
        ?? throw DomainException.NotFound("Etapa del turno no encontrada.");
}

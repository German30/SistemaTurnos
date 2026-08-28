using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SistemaTurnos.Api.Common;
using SistemaTurnos.Api.Contracts;
using SistemaTurnos.Api.Data;
using SistemaTurnos.Api.Domain;
using SistemaTurnos.Api.Domain.Entities;

namespace SistemaTurnos.Api.Services;

public interface ITicketService
{
    Task<CheckInResponse> CheckInAsync(CheckInRequest req, CancellationToken ct);
    Task<TicketResponse> GetAsync(int ticketId, CancellationToken ct);
    Task<PagedResult<TicketResponse>> ListAsync(TicketListQuery q, CancellationToken ct);
    Task<TicketTrackingResponse> TrackAsync(string ticketCode, CancellationToken ct);
    Task<TicketResponse> CancelAsync(int ticketId, CancellationToken ct);

    Task<IReadOnlyList<QueueEntryResponse>> GetQueueAsync(int departmentId, CancellationToken ct);
    Task<QueueEntryResponse?> PeekNextAsync(int departmentId, CancellationToken ct);
    Task<TicketJourneyResponse> CallNextAsync(int departmentId, int servicePointId, CancellationToken ct);
    Task<TicketJourneyResponse> RecallAsync(long journeyId, CancellationToken ct);
    Task<TicketJourneyResponse> StartAsync(long journeyId, CancellationToken ct);
    Task<TicketJourneyResponse> CompleteAsync(long journeyId, string? notes, CancellationToken ct);
    Task<TicketJourneyResponse> MarkAbsentAsync(long journeyId, CancellationToken ct);
    Task<TicketResponse> DeriveAsync(int ticketId, DeriveRequest req, CancellationToken ct);
}

public sealed class TicketService(
    ApplicationDbContext db,
    ITicketCodeGenerator codeGenerator,
    IQueuePrioritizer prioritizer,
    IRealtimeNotifier realtime,
    ICurrentUser currentUser,
    IHttpContextAccessor http,
    IOptions<QueueOptions> queueOptions,
    TimeProvider clock) : ITicketService
{
    private readonly QueueOptions _queue = queueOptions.Value;
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    // ---------------------------------------------------------------- Check-in
    public async Task<CheckInResponse> CheckInAsync(CheckInRequest req, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        Patient patient;
        Department department;
        bool isScheduled = false;
        DateTime? scheduledAt = null;
        Appointment? appointment = null;

        if (req.Method == IdentificationMethod.QrAppointment)
        {
            if (string.IsNullOrWhiteSpace(req.AppointmentCode))
                throw DomainException.Validation("Se requiere el código de la cita (QR).");

            appointment = await db.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Department)
                .FirstOrDefaultAsync(a => a.Code == req.AppointmentCode, ct)
                ?? throw DomainException.NotFound("No se encontró una cita con ese código.");

            if (appointment.Status != AppointmentStatus.Scheduled)
                throw DomainException.Conflict($"La cita no está disponible (estado {appointment.Status}).");

            patient = appointment.Patient;
            department = appointment.Department;
            isScheduled = true;
            scheduledAt = appointment.ScheduledAt;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(req.DocumentId))
                throw DomainException.Validation("Se requiere el documento del paciente.");
            if (req.DepartmentId is null)
                throw DomainException.Validation("Se requiere el área destino para una atención sin cita.");

            patient = await db.Patients.FirstOrDefaultAsync(p => p.DocumentId == req.DocumentId, ct)
                ?? throw DomainException.NotFound("Paciente no registrado. Debe registrarse en recepción.");

            department = await db.Departments.FirstOrDefaultAsync(d => d.Id == req.DepartmentId, ct)
                ?? throw DomainException.NotFound("El área indicada no existe.");
        }

        var priority = (patient.IsPriority || req.PriorityRequested)
            ? PriorityLevel.Preferential
            : PriorityLevel.Normal;

        var today = DateOnly.FromDateTime(Now);
        var number = await codeGenerator.NextNumberAsync(department.Id, today, ct);
        var code = $"{department.CodePrefix}-{number}";

        var ticket = new Ticket
        {
            ClinicId = department.ClinicId,
            PatientId = patient.Id,
            Number = number,
            TicketCode = code,
            Priority = priority,
            Status = TicketStatus.Waiting,
            IsScheduled = isScheduled,
            ScheduledAt = scheduledAt,
            IdentificationMethod = req.Method,
            CreatedAt = Now
        };
        ticket.Journey.Add(new TicketJourney
        {
            DepartmentId = department.Id,
            Sequence = 1,
            DisplayCode = code,
            Status = JourneyStatus.Pending,
            Priority = priority,
            CreatedAt = Now
        });

        db.Tickets.Add(ticket);
        if (appointment is not null) appointment.Status = AppointmentStatus.Used;

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var firstJourney = ticket.Journey.First();
        var (peopleAhead, wait) = await EstimateWaitAsync(department, firstJourney, ct);

        await realtime.QueueChangedAsync(ticket.ClinicId, department.Id, ct);

        var fullTicket = await LoadTicketAsync(ticket.Id, ct);
        var request = http.HttpContext?.Request;
        var baseUrl = request is null ? "" : $"{request.Scheme}://{request.Host}";

        return new CheckInResponse(
            Ticket: fullTicket.ToResponse(),
            PrintCode: code,
            AreaName: department.Name,
            IssuedAt: ticket.CreatedAt,
            PeopleAhead: peopleAhead,
            EstimatedWaitMinutes: wait,
            TrackingUrl: $"{baseUrl}/api/tickets/track/{code}",
            QrPayload: code);
    }

    // ------------------------------------------------------------------ Reads
    public async Task<TicketResponse> GetAsync(int ticketId, CancellationToken ct) =>
        (await LoadTicketAsync(ticketId, ct)).ToResponse();

    public async Task<PagedResult<TicketResponse>> ListAsync(TicketListQuery q, CancellationToken ct)
    {
        var query = db.Tickets
            .Include(t => t.Patient)
            .Include(t => t.Journey).ThenInclude(j => j.Department)
            .Include(t => t.Journey).ThenInclude(j => j.ServicePoint)
            .AsNoTracking()
            .AsQueryable();

        if (q.Status is { } s) query = query.Where(t => t.Status == s);
        if (q.ClinicId is { } c) query = query.Where(t => t.ClinicId == c);
        if (q.DepartmentId is { } d) query = query.Where(t => t.Journey.Any(j => j.DepartmentId == d));
        if (q.Date is { } day)
        {
            var from = day.ToDateTime(TimeOnly.MinValue);
            var to = from.AddDays(1);
            query = query.Where(t => t.CreatedAt >= from && t.CreatedAt < to);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip(q.Skip).Take(q.PageSize)
            .ToListAsync(ct);

        return new PagedResult<TicketResponse>(
            items.Select(Mappings.ToResponse).ToList(), q.Page, q.PageSize, total);
    }

    public async Task<TicketTrackingResponse> TrackAsync(string ticketCode, CancellationToken ct)
    {
        var ticket = await db.Tickets
            .Include(t => t.Patient)
            .Include(t => t.Journey).ThenInclude(j => j.Department)
            .Include(t => t.Journey).ThenInclude(j => j.ServicePoint)
            .AsNoTracking()
            .Where(t => t.TicketCode == ticketCode || t.Journey.Any(j => j.DisplayCode == ticketCode))
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefaultAsync(ct)
            ?? throw DomainException.NotFound("Turno no encontrado.");

        var current = ticket.Journey.OrderByDescending(j => j.Sequence).First();

        var (peopleAhead, wait) = current.IsTerminal
            ? (0, 0)
            : await EstimateWaitAsync(current.Department, current, ct);

        return new TicketTrackingResponse(
            TicketCode: ticket.TicketCode,
            MaskedPatient: ticket.Patient.MaskedName,
            Status: ticket.Status,
            CurrentArea: current.Department.Name,
            CurrentDisplayCode: current.DisplayCode,
            CurrentStepStatus: current.Status,
            PeopleAhead: peopleAhead,
            EstimatedWaitMinutes: wait,
            ServicePointName: current.ServicePoint?.Name);
    }

    public async Task<TicketResponse> CancelAsync(int ticketId, CancellationToken ct)
    {
        var ticket = await LoadTicketAsync(ticketId, ct);
        if (ticket.Status is TicketStatus.Completed or TicketStatus.Cancelled)
            throw DomainException.Conflict($"El turno ya está {ticket.Status}.");

        ticket.Status = TicketStatus.Cancelled;
        ticket.ClosedAt = Now;
        foreach (var j in ticket.Journey.Where(j => !j.IsTerminal))
        {
            j.Status = JourneyStatus.Skipped;
            j.EndedAt = Now;
        }

        await db.SaveChangesAsync(ct);
        foreach (var deptId in ticket.Journey.Select(j => j.DepartmentId).Distinct())
            await realtime.QueueChangedAsync(ticket.ClinicId, deptId, ct);

        return ticket.ToResponse();
    }

    // ------------------------------------------------------------------ Queue
    public async Task<IReadOnlyList<QueueEntryResponse>> GetQueueAsync(int departmentId, CancellationToken ct)
    {
        _ = await GetDepartmentAsync(departmentId, ct);
        var pending = await LoadPendingAsync(departmentId, ct);
        var now = Now;

        return prioritizer.Order(pending.Select(j => (j, j.Ticket)), now)
            .Select((x, i) => new QueueEntryResponse(
                JourneyId: x.journey.Id,
                TicketId: x.ticket.Id,
                DisplayCode: x.journey.DisplayCode,
                MaskedPatient: x.ticket.Patient.MaskedName,
                Priority: x.journey.Priority,
                Status: x.journey.Status,
                IsScheduled: x.ticket.IsScheduled,
                WaitedMinutes: (int)Math.Max(0, (now - x.journey.CreatedAt).TotalMinutes),
                Score: Math.Round(x.score, 2),
                Position: i + 1))
            .ToList();
    }

    public async Task<QueueEntryResponse?> PeekNextAsync(int departmentId, CancellationToken ct) =>
        (await GetQueueAsync(departmentId, ct)).FirstOrDefault(e => e.Status == JourneyStatus.Pending);

    public async Task<TicketJourneyResponse> CallNextAsync(int departmentId, int servicePointId, CancellationToken ct)
    {
        var department = await GetDepartmentAsync(departmentId, ct);

        var point = await db.ServicePoints.FirstOrDefaultAsync(p => p.Id == servicePointId, ct)
            ?? throw DomainException.NotFound("El puesto de atención no existe.");
        if (point.DepartmentId != departmentId)
            throw DomainException.Validation("El puesto no pertenece a esta área.");
        if (!point.IsActive || point.Status == ServicePointStatus.Paused)
            throw DomainException.Conflict("El puesto de atención está inactivo o en pausa.");

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var pending = await LoadPendingAsync(departmentId, ct, trackForUpdate: true);
        var candidate = prioritizer.Order(pending.Select(j => (j, j.Ticket)), Now)
            .Where(x => x.journey.Status == JourneyStatus.Pending)
            .Select(x => x.journey)
            .FirstOrDefault()
            ?? throw DomainException.Conflict("No hay turnos en espera para esta área.");

        candidate.Status = JourneyStatus.Called;
        candidate.CalledAt = Now;
        candidate.ServicePointId = point.Id;
        candidate.StaffUserId = currentUser.Id;

        candidate.Ticket.Status = TicketStatus.Called;
        if (point.Status == ServicePointStatus.Closed) point.Status = ServicePointStatus.Open;

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        await realtime.PublishAsync("TicketCalled", candidate.Ticket, candidate, ct);
        await realtime.QueueChangedAsync(department.ClinicId, departmentId, ct);

        return candidate.ToResponse();
    }

    public async Task<TicketJourneyResponse> RecallAsync(long journeyId, CancellationToken ct)
    {
        var journey = await LoadJourneyAsync(journeyId, ct);
        if (journey.Status is not (JourneyStatus.Called or JourneyStatus.InProgress))
            throw DomainException.Conflict("Solo se puede re-llamar un turno ya llamado.");

        journey.RecallCount++;
        journey.CalledAt = Now;
        await db.SaveChangesAsync(ct);

        await realtime.PublishAsync("TicketRecalled", journey.Ticket, journey, ct);
        return journey.ToResponse();
    }

    public async Task<TicketJourneyResponse> StartAsync(long journeyId, CancellationToken ct)
    {
        var journey = await LoadJourneyAsync(journeyId, ct);
        if (journey.Status != JourneyStatus.Called)
            throw DomainException.Conflict("El turno debe estar en estado 'Llamado' para iniciar la atención.");

        journey.Status = JourneyStatus.InProgress;
        journey.StartedAt = Now;
        journey.Ticket.Status = TicketStatus.InProgress;
        await db.SaveChangesAsync(ct);

        await realtime.PublishAsync("TicketStarted", journey.Ticket, journey, ct);
        await realtime.QueueChangedAsync(journey.Ticket.ClinicId, journey.DepartmentId, ct);
        return journey.ToResponse();
    }

    public async Task<TicketJourneyResponse> CompleteAsync(long journeyId, string? notes, CancellationToken ct)
    {
        var journey = await LoadJourneyAsync(journeyId, ct);
        if (journey.IsTerminal)
            throw DomainException.Conflict($"La etapa ya está {journey.Status}.");

        journey.Status = JourneyStatus.Completed;
        journey.EndedAt = Now;
        if (notes is not null) journey.Notes = notes;

        CloseTicketIfDone(journey.Ticket);
        await db.SaveChangesAsync(ct);

        await realtime.PublishAsync("TicketCompleted", journey.Ticket, journey, ct);
        await realtime.QueueChangedAsync(journey.Ticket.ClinicId, journey.DepartmentId, ct);
        return journey.ToResponse();
    }

    public async Task<TicketJourneyResponse> MarkAbsentAsync(long journeyId, CancellationToken ct)
    {
        var journey = await LoadJourneyAsync(journeyId, ct);
        if (journey.IsTerminal)
            throw DomainException.Conflict($"La etapa ya está {journey.Status}.");

        journey.Status = JourneyStatus.Absent;
        journey.EndedAt = Now;

        if (!journey.Ticket.Journey.Any(j => j.Id != journey.Id && !j.IsTerminal))
        {
            journey.Ticket.Status = TicketStatus.Absent;
            journey.Ticket.ClosedAt = Now;
        }

        await db.SaveChangesAsync(ct);
        await realtime.PublishAsync("TicketAbsent", journey.Ticket, journey, ct);
        await realtime.QueueChangedAsync(journey.Ticket.ClinicId, journey.DepartmentId, ct);
        return journey.ToResponse();
    }

    // -------------------------------------------------------------- Derivation
    public async Task<TicketResponse> DeriveAsync(int ticketId, DeriveRequest req, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var ticket = await db.Tickets
            .Include(t => t.Patient)
            .Include(t => t.Journey).ThenInclude(j => j.Department)
            .FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw DomainException.NotFound("Turno no encontrado.");

        var current = ticket.Journey
            .Where(j => j.Status is JourneyStatus.Called or JourneyStatus.InProgress)
            .OrderByDescending(j => j.Sequence)
            .FirstOrDefault()
            ?? throw DomainException.Conflict("El turno no tiene una atención activa para derivar.");

        var targetIds = req.TargetDepartmentIds
            .Distinct()
            .Where(id => id != current.DepartmentId)
            .ToArray();
        if (targetIds.Length == 0)
            throw DomainException.Validation("Indicá al menos un área destino distinta de la actual.");

        var targets = await db.Departments
            .Where(d => targetIds.Contains(d.Id) && d.ClinicId == ticket.ClinicId)
            .ToListAsync(ct);
        if (targets.Count != targetIds.Length)
            throw DomainException.Validation("Alguna de las áreas destino no existe o pertenece a otra sede.");

        var bump = req.PriorityBump ?? _queue.DerivationPriorityBump;
        var newPriority = (PriorityLevel)Math.Clamp((int)ticket.Priority + bump, 1, 3);

        current.Status = JourneyStatus.Completed;
        current.EndedAt = Now;
        if (req.Notes is not null) current.Notes = req.Notes;

        ticket.Priority = newPriority;
        ticket.Status = TicketStatus.Waiting;

        var seq = ticket.Journey.Max(j => j.Sequence);
        var created = new List<TicketJourney>();
        foreach (var dept in targets)
        {
            var journey = new TicketJourney
            {
                TicketId = ticket.Id,
                DepartmentId = dept.Id,
                Department = dept,
                Sequence = ++seq,
                DisplayCode = $"{dept.CodePrefix}-{ticket.Number}",
                Status = JourneyStatus.Pending,
                Priority = newPriority,
                Notes = req.Notes,
                CreatedAt = Now
            };
            ticket.Journey.Add(journey);
            created.Add(journey);
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        foreach (var journey in created)
        {
            await realtime.PublishAsync("TicketDerived", ticket, journey, ct);
            await realtime.QueueChangedAsync(ticket.ClinicId, journey.DepartmentId, ct);
        }
        await realtime.QueueChangedAsync(ticket.ClinicId, current.DepartmentId, ct);

        return (await LoadTicketAsync(ticket.Id, ct)).ToResponse();
    }

    // ----------------------------------------------------------------- Helpers
    private void CloseTicketIfDone(Ticket ticket)
    {
        if (!ticket.Journey.Any(j => !j.IsTerminal))
        {
            ticket.Status = TicketStatus.Completed;
            ticket.ClosedAt = Now;
        }
    }

    private async Task<Ticket> LoadTicketAsync(int ticketId, CancellationToken ct) =>
        await db.Tickets
            .Include(t => t.Patient)
            .Include(t => t.Journey).ThenInclude(j => j.Department)
            .Include(t => t.Journey).ThenInclude(j => j.ServicePoint)
            .FirstOrDefaultAsync(t => t.Id == ticketId, ct)
        ?? throw DomainException.NotFound("Turno no encontrado.");

    private async Task<TicketJourney> LoadJourneyAsync(long journeyId, CancellationToken ct) =>
        await db.TicketJourneys
            .Include(j => j.Department)
            .Include(j => j.ServicePoint)
            .Include(j => j.Ticket).ThenInclude(t => t.Patient)
            .Include(j => j.Ticket).ThenInclude(t => t.Journey)
            .FirstOrDefaultAsync(j => j.Id == journeyId, ct)
        ?? throw DomainException.NotFound("Etapa del turno no encontrada.");

    private async Task<Department> GetDepartmentAsync(int departmentId, CancellationToken ct) =>
        await db.Departments.FirstOrDefaultAsync(d => d.Id == departmentId, ct)
        ?? throw DomainException.NotFound("Área no encontrada.");

    private async Task<List<TicketJourney>> LoadPendingAsync(
        int departmentId, CancellationToken ct, bool trackForUpdate = false)
    {
        var query = db.TicketJourneys
            .Include(j => j.Ticket).ThenInclude(t => t.Patient)
            .Include(j => j.Department)
            .Include(j => j.ServicePoint)
            .Where(j => j.DepartmentId == departmentId
                        && (j.Status == JourneyStatus.Pending
                            || j.Status == JourneyStatus.Called
                            || j.Status == JourneyStatus.InProgress));

        if (!trackForUpdate) query = query.AsNoTracking();
        return await query.ToListAsync(ct);
    }

    private async Task<(int peopleAhead, int waitMinutes)> EstimateWaitAsync(
        Department department, TicketJourney journey, CancellationToken ct)
    {
        var pending = await LoadPendingAsync(department.Id, ct);
        var now = Now;
        var myScore = prioritizer.Score(journey, journey.Ticket ?? await ResolveTicketAsync(journey, ct), now);

        var ahead = prioritizer.Order(pending.Select(j => (j, j.Ticket)), now)
            .Count(x => x.journey.Id != journey.Id
                        && (x.journey.Status != JourneyStatus.Pending || x.score >= myScore));

        var activePoints = await db.ServicePoints
            .CountAsync(p => p.DepartmentId == department.Id && p.IsActive && p.Status == ServicePointStatus.Open, ct);
        var lanes = Math.Max(1, activePoints);

        var wait = (int)Math.Ceiling(ahead / (double)lanes * department.DefaultServiceMinutes);
        return (ahead, wait);
    }

    private async Task<Ticket> ResolveTicketAsync(TicketJourney journey, CancellationToken ct) =>
        await db.Tickets.FirstAsync(t => t.Id == journey.TicketId, ct);
}

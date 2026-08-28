using System.ComponentModel.DataAnnotations;
using SistemaTurnos.Api.Common;
using SistemaTurnos.Api.Domain;

namespace SistemaTurnos.Api.Contracts;

public sealed class TicketListQuery : PageQuery
{
    public TicketStatus? Status { get; set; }
    public int? ClinicId { get; set; }
    public int? DepartmentId { get; set; }
    public DateOnly? Date { get; set; }
}

/// <summary>Check-in en kiosco / recepción (CU-01, RF-01).</summary>
public sealed record CheckInRequest(
    [Required] IdentificationMethod Method,
    // DNI / cédula cuando el método es Document o ManualSearch.
    string? DocumentId,
    // Código del QR de la cita previa cuando el método es QrAppointment.
    string? AppointmentCode,
    // Área destino para walk-in (sin cita). Requerido si no se envía AppointmentCode.
    int? DepartmentId,
    // Preferencia declarada en el kiosco (adulto mayor, embarazo, discapacidad...).
    bool PriorityRequested = false);

public sealed record TicketJourneyResponse(
    long Id,
    int TicketId,
    int DepartmentId,
    string DepartmentName,
    string DisplayCode,
    int Sequence,
    JourneyStatus Status,
    PriorityLevel Priority,
    PharmacyStage PharmacyStage,
    int? ServicePointId,
    string? ServicePointName,
    int? StaffUserId,
    int RecallCount,
    DateTime? CalledAt,
    DateTime? StartedAt,
    DateTime? EndedAt,
    string? Notes);

public sealed record TicketResponse(
    int Id,
    string TicketCode,
    int Number,
    int ClinicId,
    int PatientId,
    string PatientName,
    PriorityLevel Priority,
    TicketStatus Status,
    bool IsScheduled,
    DateTime? ScheduledAt,
    IdentificationMethod IdentificationMethod,
    int? OriginTicketId,
    DateTime CreatedAt,
    DateTime? ClosedAt,
    IReadOnlyList<TicketJourneyResponse> Journey);

/// <summary>Respuesta del check-in con datos para la impresión del ticket físico (RF-02).</summary>
public sealed record CheckInResponse(
    TicketResponse Ticket,
    string PrintCode,
    string AreaName,
    DateTime IssuedAt,
    int PeopleAhead,
    int EstimatedWaitMinutes,
    string TrackingUrl,
    string QrPayload);

/// <summary>Vista pública para el seguimiento desde el celular (sin datos personales, RNF privacidad).</summary>
public sealed record TicketTrackingResponse(
    string TicketCode,
    string MaskedPatient,
    TicketStatus Status,
    string CurrentArea,
    string CurrentDisplayCode,
    JourneyStatus CurrentStepStatus,
    int PeopleAhead,
    int EstimatedWaitMinutes,
    string? ServicePointName);

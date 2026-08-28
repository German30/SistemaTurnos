namespace SistemaTurnos.Api.Domain.Entities;

/// <summary>
/// Una etapa del recorrido del turno en un área concreta (tabla <c>ticket_journey</c>).
/// Cada derivación inter-área agrega una fila nueva.
/// </summary>
public class TicketJourney
{
    public long Id { get; set; }

    public int TicketId { get; set; }
    public Ticket Ticket { get; set; } = null!;

    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    public int? ServicePointId { get; set; }
    public ServicePoint? ServicePoint { get; set; }

    /// <summary>Profesional que atiende esta etapa.</summary>
    public int? StaffUserId { get; set; }
    public StaffUser? StaffUser { get; set; }

    /// <summary>Orden de la etapa dentro del recorrido del ticket (1, 2, 3...).</summary>
    public int Sequence { get; set; }

    /// <summary>Código mostrado en pantallas para esta etapa. Ej: <c>LAB-104</c>.</summary>
    public string DisplayCode { get; set; } = null!;

    public JourneyStatus Status { get; set; } = JourneyStatus.Pending;

    /// <summary>Prioridad efectiva de la etapa (puede incrementarse en una derivación).</summary>
    public PriorityLevel Priority { get; set; } = PriorityLevel.Normal;

    /// <summary>Sub-estado de farmacia (RF-06). Solo relevante en áreas de tipo Pharmacy.</summary>
    public PharmacyStage PharmacyStage { get; set; } = PharmacyStage.None;

    public int RecallCount { get; set; }

    public DateTime? CalledAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }

    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }

    public bool IsTerminal =>
        Status is JourneyStatus.Completed or JourneyStatus.Absent or JourneyStatus.Skipped;
}

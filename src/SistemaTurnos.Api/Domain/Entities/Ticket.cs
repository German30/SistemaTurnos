namespace SistemaTurnos.Api.Domain.Entities;

/// <summary>Turno del paciente (tabla <c>tickets</c>). Agrupa todas las etapas del recorrido.</summary>
public class Ticket
{
    public int Id { get; set; }
    public int ClinicId { get; set; }
    public Clinic Clinic { get; set; } = null!;

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    /// <summary>Número secuencial diario compartido por todas las etapas. Ej: el <c>104</c> de <c>MED-104</c>.</summary>
    public int Number { get; set; }

    /// <summary>Código del área de ingreso. Ej: <c>MED-104</c>.</summary>
    public string TicketCode { get; set; } = null!;

    public PriorityLevel Priority { get; set; } = PriorityLevel.Normal;
    public TicketStatus Status { get; set; } = TicketStatus.Waiting;

    public bool IsScheduled { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public IdentificationMethod IdentificationMethod { get; set; }

    /// <summary>Ticket del que proviene esta derivación, si aplica (CU-03).</summary>
    public int? OriginTicketId { get; set; }
    public Ticket? OriginTicket { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? ClosedAt { get; set; }

    public ICollection<TicketJourney> Journey { get; set; } = new List<TicketJourney>();
}

namespace SistemaTurnos.Api.Domain.Entities;

/// <summary>Cita previa agendada. El código se codifica en el QR que se escanea en el kiosco (CU-01).</summary>
public class Appointment
{
    public int Id { get; set; }
    public int ClinicId { get; set; }
    public Clinic Clinic { get; set; } = null!;

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    /// <summary>Token opaco embebido en el QR.</summary>
    public string Code { get; set; } = null!;

    public DateTime ScheduledAt { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Scheduled;
    public DateTime CreatedAt { get; set; }
}

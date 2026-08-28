namespace SistemaTurnos.Api.Domain.Entities;

/// <summary>Puesto de atención: consultorio, box de laboratorio o ventanilla (tabla <c>service_points</c>).</summary>
public class ServicePoint
{
    public int Id { get; set; }
    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    public string Name { get; set; } = null!;
    public bool IsActive { get; set; } = true;
    public ServicePointStatus Status { get; set; } = ServicePointStatus.Closed;

    /// <summary>Profesional que tiene el puesto tomado en este momento, si corresponde.</summary>
    public int? CurrentStaffUserId { get; set; }
    public StaffUser? CurrentStaffUser { get; set; }
}

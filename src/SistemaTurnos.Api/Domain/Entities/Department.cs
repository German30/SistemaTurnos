namespace SistemaTurnos.Api.Domain.Entities;

/// <summary>Área o departamento dentro de una sede (tabla <c>departments</c>).</summary>
public class Department
{
    public int Id { get; set; }
    public int ClinicId { get; set; }
    public Clinic Clinic { get; set; } = null!;

    public string Name { get; set; } = null!;

    /// <summary>Prefijo del código de ticket. Ej: <c>MED</c>, <c>LAB</c>, <c>FAR</c>.</summary>
    public string CodePrefix { get; set; } = null!;

    public DepartmentKind Kind { get; set; } = DepartmentKind.Other;

    /// <summary>Minutos de atención estimados por defecto, usado para el tiempo de espera previsto.</summary>
    public int DefaultServiceMinutes { get; set; } = 10;

    public DateTime CreatedAt { get; set; }

    public ICollection<ServicePoint> ServicePoints { get; set; } = new List<ServicePoint>();
}

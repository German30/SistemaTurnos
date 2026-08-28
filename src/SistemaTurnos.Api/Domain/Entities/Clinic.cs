namespace SistemaTurnos.Api.Domain.Entities;

/// <summary>Sede física de la clínica (tabla <c>clinics</c>).</summary>
public class Clinic
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Address { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<Department> Departments { get; set; } = new List<Department>();
}

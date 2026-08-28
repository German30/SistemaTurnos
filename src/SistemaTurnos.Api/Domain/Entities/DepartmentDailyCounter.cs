namespace SistemaTurnos.Api.Domain.Entities;

/// <summary>
/// Contador secuencial de tickets por área y por día. Garantiza numeración
/// correlativa (MED-1, MED-2, ...) reiniciada cada jornada.
/// </summary>
public class DepartmentDailyCounter
{
    public int DepartmentId { get; set; }
    public DateOnly Date { get; set; }
    public int LastNumber { get; set; }
}

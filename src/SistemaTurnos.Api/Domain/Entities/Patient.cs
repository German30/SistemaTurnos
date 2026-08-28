namespace SistemaTurnos.Api.Domain.Entities;

/// <summary>Paciente (tabla <c>patients</c>).</summary>
public class Patient
{
    public int Id { get; set; }
    public string DocumentId { get; set; } = null!;
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string? Phone { get; set; }
    public string? Email { get; set; }

    /// <summary>Requiere atención preferencial por defecto (adulto mayor, discapacidad, etc.).</summary>
    public bool IsPriority { get; set; }

    public DateTime CreatedAt { get; set; }

    public string FullName => $"{FirstName} {LastName}".Trim();

    /// <summary>Iniciales enmascaradas para pantallas públicas (RNF de privacidad).</summary>
    public string MaskedName
    {
        get
        {
            var f = string.IsNullOrWhiteSpace(FirstName) ? "" : $"{char.ToUpperInvariant(FirstName[0])}.";
            var l = string.IsNullOrWhiteSpace(LastName) ? "" : $"{char.ToUpperInvariant(LastName[0])}.";
            return $"{f}{l}";
        }
    }
}

namespace SistemaTurnos.Api.Domain.Entities;

/// <summary>Usuario del personal (médico, recepción, laboratorista, farmacéutico, admin).</summary>
public class StaffUser
{
    public int Id { get; set; }
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public StaffRole Role { get; set; }

    /// <summary>Sede a la que pertenece. Null para administradores globales.</summary>
    public int? ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Todo token emitido antes de este instante se considera inválido. Se actualiza al
    /// cerrar todas las sesiones, cambiar la contraseña, cambiar el rol o dar de baja al usuario.
    /// </summary>
    public DateTime? TokensValidFrom { get; set; }
}

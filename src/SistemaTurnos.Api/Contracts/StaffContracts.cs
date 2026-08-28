using System.ComponentModel.DataAnnotations;
using SistemaTurnos.Api.Common;
using SistemaTurnos.Api.Domain;

namespace SistemaTurnos.Api.Contracts;

public sealed class StaffListQuery : PageQuery
{
    public StaffRole? Role { get; set; }
    public int? ClinicId { get; set; }
    public bool? Active { get; set; }

    /// <summary>Texto libre: coincide con nombre o email.</summary>
    public string? Search { get; set; }
}

public sealed record UpdateStaffRoleRequest([Required] StaffRole Role, int? ClinicId);

public sealed record ResetPasswordRequest([Required, MinLength(8)] string NewPassword);

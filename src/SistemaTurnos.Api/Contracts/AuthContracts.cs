using System.ComponentModel.DataAnnotations;
using SistemaTurnos.Api.Domain;

namespace SistemaTurnos.Api.Contracts;

public sealed record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public sealed record RegisterStaffRequest(
    [Required] string FullName,
    [Required, EmailAddress] string Email,
    [Required, MinLength(8)] string Password,
    [Required] StaffRole Role,
    int? ClinicId);

public sealed record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required, MinLength(8)] string NewPassword);

public sealed record AuthResponse(
    string AccessToken,
    DateTime ExpiresAt,
    StaffProfileResponse User);

public sealed record StaffProfileResponse(
    int Id,
    string FullName,
    string Email,
    StaffRole Role,
    int? ClinicId,
    bool IsActive);

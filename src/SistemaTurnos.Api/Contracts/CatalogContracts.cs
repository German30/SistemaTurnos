using System.ComponentModel.DataAnnotations;
using SistemaTurnos.Api.Domain;

namespace SistemaTurnos.Api.Contracts;

// ----- Clinics -------------------------------------------------------------
public sealed record ClinicRequest([Required] string Name, string? Address);
public sealed record ClinicResponse(int Id, string Name, string? Address, DateTime CreatedAt);

// ----- Departments -------------------------------------------------------------
public sealed record DepartmentRequest(
    [Required] int ClinicId,
    [Required] string Name,
    [Required, MaxLength(5)] string CodePrefix,
    [Required] DepartmentKind Kind,
    [Range(1, 240)] int DefaultServiceMinutes = 10);

public sealed record DepartmentResponse(
    int Id, int ClinicId, string Name, string CodePrefix, DepartmentKind Kind, int DefaultServiceMinutes);

// ----- Service points -------------------------------------------------------------
public sealed record ServicePointRequest(
    [Required] int DepartmentId,
    [Required] string Name,
    bool IsActive = true);

public sealed record ServicePointResponse(
    int Id, int DepartmentId, string Name, bool IsActive,
    ServicePointStatus Status, int? CurrentStaffUserId);

public sealed record AssignStaffRequest([Required] int StaffUserId);

// ----- Patients -------------------------------------------------------------
public sealed record PatientRequest(
    [Required, MaxLength(20)] string DocumentId,
    [Required] string FirstName,
    [Required] string LastName,
    string? Phone,
    [EmailAddress] string? Email,
    bool IsPriority = false);

public sealed record PatientResponse(
    int Id, string DocumentId, string FirstName, string LastName,
    string? Phone, string? Email, bool IsPriority, DateTime CreatedAt);

// ----- Appointments -------------------------------------------------------------
public sealed record AppointmentRequest(
    [Required] int ClinicId,
    [Required] int PatientId,
    [Required] int DepartmentId,
    [Required] DateTime ScheduledAt);

public sealed record AppointmentResponse(
    int Id, int ClinicId, int PatientId, int DepartmentId,
    string Code, DateTime ScheduledAt, AppointmentStatus Status);

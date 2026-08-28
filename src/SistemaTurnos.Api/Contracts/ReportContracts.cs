namespace SistemaTurnos.Api.Contracts;

/// <summary>Filtro común de los reportes analíticos (RF-07).</summary>
public sealed class ReportFilter
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public int? ClinicId { get; set; }
    public int? DepartmentId { get; set; }
}

public sealed record WaitingTimeRow(
    int DepartmentId,
    string DepartmentName,
    int SampleSize,
    double AvgWaitMinutes,
    double MedianWaitMinutes,
    double MaxWaitMinutes);

public sealed record ServiceTimeRow(
    int DepartmentId,
    string DepartmentName,
    int? StaffUserId,
    string? StaffName,
    int SampleSize,
    double AvgServiceMinutes,
    double MaxServiceMinutes);

public sealed record NoShowRow(
    int DepartmentId,
    string DepartmentName,
    int? StaffUserId,
    string? StaffName,
    int Total,
    int Absent,
    double NoShowRate);

public sealed record ReportEnvelope<T>(
    DateTime From,
    DateTime To,
    IReadOnlyList<T> Rows);

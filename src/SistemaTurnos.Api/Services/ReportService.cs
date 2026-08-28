using Microsoft.EntityFrameworkCore;
using SistemaTurnos.Api.Contracts;
using SistemaTurnos.Api.Data;
using SistemaTurnos.Api.Domain;

namespace SistemaTurnos.Api.Services;

/// <summary>Analítica operativa (RF-07): TME, TMA y tasa de ausentismo.</summary>
public interface IReportService
{
    Task<ReportEnvelope<WaitingTimeRow>> WaitingTimesAsync(ReportFilter filter, CancellationToken ct);
    Task<ReportEnvelope<ServiceTimeRow>> ServiceTimesAsync(ReportFilter filter, CancellationToken ct);
    Task<ReportEnvelope<NoShowRow>> NoShowAsync(ReportFilter filter, CancellationToken ct);
}

public sealed class ReportService(ApplicationDbContext db, TimeProvider clock) : IReportService
{
    private sealed record Sample(
        int DepartmentId, string DepartmentName, int? StaffUserId, string? StaffName,
        JourneyStatus Status, DateTime CreatedAt, DateTime? CalledAt, DateTime? StartedAt, DateTime? EndedAt);

    private async Task<(DateTime from, DateTime to, List<Sample> rows)> LoadAsync(
        ReportFilter filter, CancellationToken ct)
    {
        var to = filter.To ?? clock.GetUtcNow().UtcDateTime;
        var from = filter.From ?? to.AddDays(-30);

        var q = db.TicketJourneys
            .Include(j => j.Department)
            .Include(j => j.StaffUser)
            .AsNoTracking()
            .Where(j => j.CreatedAt >= from && j.CreatedAt <= to);

        if (filter.ClinicId is { } clinicId)
            q = q.Where(j => j.Department.ClinicId == clinicId);
        if (filter.DepartmentId is { } deptId)
            q = q.Where(j => j.DepartmentId == deptId);

        var rows = await q.Select(j => new Sample(
            j.DepartmentId, j.Department.Name, j.StaffUserId,
            j.StaffUser != null ? j.StaffUser.FullName : null,
            j.Status, j.CreatedAt, j.CalledAt, j.StartedAt, j.EndedAt)).ToListAsync(ct);

        return (from, to, rows);
    }

    public async Task<ReportEnvelope<WaitingTimeRow>> WaitingTimesAsync(ReportFilter filter, CancellationToken ct)
    {
        var (from, to, rows) = await LoadAsync(filter, ct);

        var result = rows
            .Where(r => r.CalledAt is not null)
            .GroupBy(r => new { r.DepartmentId, r.DepartmentName })
            .Select(g =>
            {
                var waits = g.Select(r => (r.CalledAt!.Value - r.CreatedAt).TotalMinutes)
                             .Where(m => m >= 0).OrderBy(m => m).ToList();
                return new WaitingTimeRow(
                    g.Key.DepartmentId, g.Key.DepartmentName, waits.Count,
                    Round(waits.DefaultIfEmpty(0).Average()),
                    Round(Median(waits)),
                    Round(waits.DefaultIfEmpty(0).Max()));
            })
            .OrderBy(r => r.DepartmentName)
            .ToList();

        return new ReportEnvelope<WaitingTimeRow>(from, to, result);
    }

    public async Task<ReportEnvelope<ServiceTimeRow>> ServiceTimesAsync(ReportFilter filter, CancellationToken ct)
    {
        var (from, to, rows) = await LoadAsync(filter, ct);

        var result = rows
            .Where(r => r is { StartedAt: not null, EndedAt: not null, Status: JourneyStatus.Completed })
            .GroupBy(r => new { r.DepartmentId, r.DepartmentName, r.StaffUserId, r.StaffName })
            .Select(g =>
            {
                var durations = g.Select(r => (r.EndedAt!.Value - r.StartedAt!.Value).TotalMinutes)
                                 .Where(m => m >= 0).ToList();
                return new ServiceTimeRow(
                    g.Key.DepartmentId, g.Key.DepartmentName, g.Key.StaffUserId, g.Key.StaffName,
                    durations.Count,
                    Round(durations.DefaultIfEmpty(0).Average()),
                    Round(durations.DefaultIfEmpty(0).Max()));
            })
            .OrderBy(r => r.DepartmentName).ThenBy(r => r.StaffName)
            .ToList();

        return new ReportEnvelope<ServiceTimeRow>(from, to, result);
    }

    public async Task<ReportEnvelope<NoShowRow>> NoShowAsync(ReportFilter filter, CancellationToken ct)
    {
        var (from, to, rows) = await LoadAsync(filter, ct);

        var result = rows
            .Where(r => r.Status is JourneyStatus.Completed or JourneyStatus.Absent)
            .GroupBy(r => new { r.DepartmentId, r.DepartmentName, r.StaffUserId, r.StaffName })
            .Select(g =>
            {
                var total = g.Count();
                var absent = g.Count(r => r.Status == JourneyStatus.Absent);
                return new NoShowRow(
                    g.Key.DepartmentId, g.Key.DepartmentName, g.Key.StaffUserId, g.Key.StaffName,
                    total, absent, total == 0 ? 0 : Round(absent * 100d / total));
            })
            .OrderByDescending(r => r.NoShowRate)
            .ToList();

        return new ReportEnvelope<NoShowRow>(from, to, result);
    }

    private static double Round(double v) => Math.Round(v, 2);

    private static double Median(IReadOnlyList<double> sorted)
    {
        if (sorted.Count == 0) return 0;
        var mid = sorted.Count / 2;
        return sorted.Count % 2 == 0 ? (sorted[mid - 1] + sorted[mid]) / 2 : sorted[mid];
    }
}

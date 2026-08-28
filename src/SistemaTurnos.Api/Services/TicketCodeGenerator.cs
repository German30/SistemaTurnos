using Microsoft.EntityFrameworkCore;
using SistemaTurnos.Api.Data;

namespace SistemaTurnos.Api.Services;

public interface ITicketCodeGenerator
{
    /// <summary>Reserva el próximo número correlativo del área para la fecha dada.</summary>
    Task<int> NextNumberAsync(int departmentId, DateOnly date, CancellationToken ct);
}

public sealed class TicketCodeGenerator(ApplicationDbContext db) : ITicketCodeGenerator
{
    public async Task<int> NextNumberAsync(int departmentId, DateOnly date, CancellationToken ct)
    {
        // Upsert atómico: si la fila del día no existe la crea en 1, si existe incrementa.
        // El bloqueo de fila de MySQL serializa los check-in concurrentes del mismo área.
        await db.Database.ExecuteSqlInterpolatedAsync(
            $@"INSERT INTO department_daily_counters (DepartmentId, `Date`, LastNumber)
               VALUES ({departmentId}, {date}, 1)
               ON DUPLICATE KEY UPDATE LastNumber = LastNumber + 1", ct);

        var counter = await db.DepartmentDailyCounters
            .AsNoTracking()
            .FirstAsync(c => c.DepartmentId == departmentId && c.Date == date, ct);

        return counter.LastNumber;
    }
}

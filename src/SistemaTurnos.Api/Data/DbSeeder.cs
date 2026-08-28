using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SistemaTurnos.Api.Common;
using SistemaTurnos.Api.Domain;
using SistemaTurnos.Api.Domain.Entities;

namespace SistemaTurnos.Api.Data;

/// <summary>
/// Aplica las migraciones pendientes al arrancar y, opcionalmente, carga datos de
/// catálogo de ejemplo. NO crea usuarios: las credenciales de acceso viven solo en
/// la base (tabla <c>staff_users</c>). El administrador inicial se crea vía
/// <c>POST /api/auth/register</c>, permitido sin token mientras la tabla esté vacía.
/// </summary>
public sealed class DbSeeder(
    IServiceProvider services,
    IOptions<SeedOptions> options,
    ILogger<DbSeeder> logger) : IHostedService
{
    private readonly SeedOptions _o = options.Value;

    public async Task StartAsync(CancellationToken ct)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        logger.LogInformation("Aplicando migraciones pendientes...");
        await db.Database.MigrateAsync(ct);

        if (_o.DemoData && !await db.Clinics.AnyAsync(ct))
            await SeedDemoCatalogAsync(db, ct);

        if (!await db.StaffUsers.AnyAsync(ct))
            logger.LogWarning(
                "No hay usuarios en 'staff_users'. Creá el administrador inicial con " +
                "POST /api/auth/register (permitido sin token mientras la tabla esté vacía).");
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;

    /// <summary>Datos de catálogo de ejemplo (sedes, áreas, puestos, pacientes). Sin credenciales.</summary>
    private async Task SeedDemoCatalogAsync(ApplicationDbContext db, CancellationToken ct)
    {
        var clinic = new Clinic { Name = "Clínica Central", Address = "Av. Siempreviva 742", CreatedAt = DateTime.UtcNow };
        clinic.Departments.Add(new Department { Name = "Recepción", CodePrefix = "REC", Kind = DepartmentKind.Reception, DefaultServiceMinutes = 4, CreatedAt = DateTime.UtcNow });
        clinic.Departments.Add(new Department { Name = "Medicina General", CodePrefix = "MED", Kind = DepartmentKind.Medical, DefaultServiceMinutes = 15, CreatedAt = DateTime.UtcNow });
        clinic.Departments.Add(new Department { Name = "Laboratorio", CodePrefix = "LAB", Kind = DepartmentKind.Laboratory, DefaultServiceMinutes = 8, CreatedAt = DateTime.UtcNow });
        clinic.Departments.Add(new Department { Name = "Farmacia", CodePrefix = "FAR", Kind = DepartmentKind.Pharmacy, DefaultServiceMinutes = 6, CreatedAt = DateTime.UtcNow });
        db.Clinics.Add(clinic);
        await db.SaveChangesAsync(ct);

        foreach (var dept in clinic.Departments)
        {
            var count = dept.Kind == DepartmentKind.Medical ? 3 : 2;
            for (var i = 1; i <= count; i++)
                db.ServicePoints.Add(new ServicePoint
                {
                    DepartmentId = dept.Id,
                    Name = dept.Kind == DepartmentKind.Medical ? $"Consultorio {i}" : $"Ventanilla {i}",
                    IsActive = true,
                    Status = ServicePointStatus.Open
                });
        }

        db.Patients.Add(new Patient { DocumentId = "30111222", FirstName = "Ana", LastName = "García", Phone = "1145550001", IsPriority = false, CreatedAt = DateTime.UtcNow });
        db.Patients.Add(new Patient { DocumentId = "28999888", FirstName = "Luis", LastName = "Pérez", Phone = "1145550002", IsPriority = true, CreatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Datos demo sembrados (clínica, áreas, puestos, pacientes).");
    }
}

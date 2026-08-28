using Microsoft.EntityFrameworkCore;
using SistemaTurnos.Api.Domain.Entities;

namespace SistemaTurnos.Api.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<ServicePoint> ServicePoints => Set<ServicePoint>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<StaffUser> StaffUsers => Set<StaffUser>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketJourney> TicketJourneys => Set<TicketJourney>();
    public DbSet<DepartmentDailyCounter> DepartmentDailyCounters => Set<DepartmentDailyCounter>();
    public DbSet<RevokedToken> RevokedTokens => Set<RevokedToken>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Clinic>(e =>
        {
            e.ToTable("clinics");
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Address).HasColumnType("text");
            e.Property(x => x.CreatedAt);
        });

        b.Entity<Department>(e =>
        {
            e.ToTable("departments");
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.CodePrefix).HasMaxLength(5).IsRequired();
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.CreatedAt);
            e.HasOne(x => x.Clinic).WithMany(x => x.Departments)
                .HasForeignKey(x => x.ClinicId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.ClinicId, x.CodePrefix }).IsUnique();
        });

        b.Entity<ServicePoint>(e =>
        {
            e.ToTable("service_points");
            e.Property(x => x.Name).HasMaxLength(50).IsRequired();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.Department).WithMany(x => x.ServicePoints)
                .HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.CurrentStaffUser).WithMany()
                .HasForeignKey(x => x.CurrentStaffUserId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<Patient>(e =>
        {
            e.ToTable("patients");
            e.Property(x => x.DocumentId).HasMaxLength(20).IsRequired();
            e.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
            e.Property(x => x.LastName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Phone).HasMaxLength(20);
            e.Property(x => x.Email).HasMaxLength(100);
            e.Property(x => x.CreatedAt);
            e.HasIndex(x => x.DocumentId).IsUnique();
            e.Ignore(x => x.FullName);
            e.Ignore(x => x.MaskedName);
        });

        b.Entity<StaffUser>(e =>
        {
            e.ToTable("staff_users");
            e.Property(x => x.FullName).HasMaxLength(120).IsRequired();
            e.Property(x => x.Email).HasMaxLength(150).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(200).IsRequired();
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.CreatedAt);
            e.HasIndex(x => x.Email).IsUnique();
            e.HasOne(x => x.Clinic).WithMany()
                .HasForeignKey(x => x.ClinicId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<Appointment>(e =>
        {
            e.ToTable("appointments");
            e.Property(x => x.Code).HasMaxLength(40).IsRequired();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.CreatedAt);
            e.HasIndex(x => x.Code).IsUnique();
            e.HasIndex(x => new { x.PatientId, x.ScheduledAt });
            e.HasOne(x => x.Clinic).WithMany().HasForeignKey(x => x.ClinicId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Patient).WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Ticket>(e =>
        {
            e.ToTable("tickets");
            e.Property(x => x.TicketCode).HasMaxLength(15).IsRequired();
            e.Property(x => x.Priority).HasConversion<string>().HasMaxLength(15);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.IdentificationMethod).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.CreatedAt);
            e.HasOne(x => x.Clinic).WithMany().HasForeignKey(x => x.ClinicId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Patient).WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.OriginTicket).WithMany().HasForeignKey(x => x.OriginTicketId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.Status, x.ClinicId });
            e.HasIndex(x => x.TicketCode);
        });

        b.Entity<TicketJourney>(e =>
        {
            e.ToTable("ticket_journey");
            e.Property(x => x.DisplayCode).HasMaxLength(15).IsRequired();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Priority).HasConversion<string>().HasMaxLength(15);
            e.Property(x => x.PharmacyStage).HasConversion<string>().HasMaxLength(15);
            e.Property(x => x.Notes).HasColumnType("text");
            e.Property(x => x.CreatedAt);
            e.Ignore(x => x.IsTerminal);
            e.HasOne(x => x.Ticket).WithMany(x => x.Journey)
                .HasForeignKey(x => x.TicketId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ServicePoint).WithMany().HasForeignKey(x => x.ServicePointId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.StaffUser).WithMany().HasForeignKey(x => x.StaffUserId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => new { x.DepartmentId, x.Status });
            e.HasIndex(x => new { x.TicketId, x.Sequence });
        });

        b.Entity<DepartmentDailyCounter>(e =>
        {
            e.ToTable("department_daily_counters");
            e.HasKey(x => new { x.DepartmentId, x.Date });
        });

        b.Entity<RevokedToken>(e =>
        {
            e.ToTable("revoked_tokens");
            e.HasKey(x => x.Jti);
            e.Property(x => x.Jti).HasMaxLength(64);
            e.HasIndex(x => x.ExpiresAt);
        });
    }
}

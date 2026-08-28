using SistemaTurnos.Api.Contracts;
using SistemaTurnos.Api.Domain.Entities;

namespace SistemaTurnos.Api.Common;

/// <summary>Proyecciones entidad → DTO de respuesta.</summary>
public static class Mappings
{
    public static ClinicResponse ToResponse(this Clinic c) =>
        new(c.Id, c.Name, c.Address, c.CreatedAt);

    public static DepartmentResponse ToResponse(this Department d) =>
        new(d.Id, d.ClinicId, d.Name, d.CodePrefix, d.Kind, d.DefaultServiceMinutes);

    public static ServicePointResponse ToResponse(this ServicePoint s) =>
        new(s.Id, s.DepartmentId, s.Name, s.IsActive, s.Status, s.CurrentStaffUserId);

    public static PatientResponse ToResponse(this Patient p) =>
        new(p.Id, p.DocumentId, p.FirstName, p.LastName, p.Phone, p.Email, p.IsPriority, p.CreatedAt);

    public static AppointmentResponse ToResponse(this Appointment a) =>
        new(a.Id, a.ClinicId, a.PatientId, a.DepartmentId, a.Code, a.ScheduledAt, a.Status);

    public static StaffProfileResponse ToProfile(this StaffUser u) =>
        new(u.Id, u.FullName, u.Email, u.Role, u.ClinicId, u.IsActive);

    public static TicketJourneyResponse ToResponse(this TicketJourney j) =>
        new(j.Id, j.TicketId, j.DepartmentId, j.Department?.Name ?? "", j.DisplayCode, j.Sequence, j.Status,
            j.Priority, j.PharmacyStage, j.ServicePointId, j.ServicePoint?.Name, j.StaffUserId,
            j.RecallCount, j.CalledAt, j.StartedAt, j.EndedAt, j.Notes);

    public static TicketResponse ToResponse(this Ticket t) =>
        new(t.Id, t.TicketCode, t.Number, t.ClinicId, t.PatientId,
            t.Patient?.FullName ?? "", t.Priority, t.Status, t.IsScheduled, t.ScheduledAt,
            t.IdentificationMethod, t.OriginTicketId, t.CreatedAt, t.ClosedAt,
            t.Journey.OrderBy(j => j.Sequence).Select(ToResponse).ToList());
}

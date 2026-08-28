using Microsoft.AspNetCore.SignalR;

namespace SistemaTurnos.Api.Hubs;

/// <summary>
/// Canal en tiempo real para paneles profesionales y pantallas de sala de espera (RF-04).
/// Los clientes se suscriben a grupos por clínica o por área y reciben el evento
/// <c>ticketEvent</c> con &lt; 500 ms de latencia.
/// </summary>
public sealed class TicketsHub : Hub
{
    public static string ClinicGroup(int clinicId) => $"clinic-{clinicId}";
    public static string DepartmentGroup(int departmentId) => $"department-{departmentId}";

    public Task SubscribeClinic(int clinicId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, ClinicGroup(clinicId));

    public Task UnsubscribeClinic(int clinicId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, ClinicGroup(clinicId));

    public Task SubscribeDepartment(int departmentId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, DepartmentGroup(departmentId));

    public Task UnsubscribeDepartment(int departmentId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, DepartmentGroup(departmentId));
}

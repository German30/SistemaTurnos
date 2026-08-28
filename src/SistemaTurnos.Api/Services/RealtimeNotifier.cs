using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using SistemaTurnos.Api.Common;
using SistemaTurnos.Api.Contracts;
using SistemaTurnos.Api.Domain.Entities;
using SistemaTurnos.Api.Hubs;

namespace SistemaTurnos.Api.Services;

public interface IRealtimeNotifier
{
    Task PublishAsync(string type, Ticket ticket, TicketJourney journey, CancellationToken ct = default);
    Task QueueChangedAsync(int clinicId, int departmentId, CancellationToken ct = default);
}

public sealed class SignalRRealtimeNotifier(
    IHubContext<TicketsHub> hub,
    IOptions<DisplayOptions> display) : IRealtimeNotifier
{
    private readonly DisplayOptions _display = display.Value;

    public async Task PublishAsync(string type, Ticket ticket, TicketJourney journey, CancellationToken ct = default)
    {
        var dept = journey.Department;
        var maskedPatient = ticket.Patient?.MaskedName ?? "";
        var pointName = journey.ServicePoint?.Name;

        var ttsText = type switch
        {
            "TicketCalled" or "TicketRecalled" =>
                $"Turno {Spell(journey.DisplayCode)}, {(pointName ?? dept?.Name ?? "")}",
            "PharmacyReady" => $"Receta lista para {Spell(journey.DisplayCode)}",
            _ => $"Turno {Spell(journey.DisplayCode)}"
        };

        var evt = new RealtimeTicketEvent(
            Type: type,
            ClinicId: ticket.ClinicId,
            DepartmentId: journey.DepartmentId,
            JourneyId: journey.Id,
            TicketId: ticket.Id,
            DisplayCode: journey.DisplayCode,
            MaskedPatient: maskedPatient,
            Status: journey.Status,
            ServicePointName: pointName,
            DepartmentName: dept?.Name,
            TtsText: ttsText,
            Voice: _display.Voice,
            Volume: _display.Volume,
            Timestamp: DateTime.UtcNow);

        await Task.WhenAll(
            hub.Clients.Group(TicketsHub.DepartmentGroup(journey.DepartmentId))
                .SendAsync("ticketEvent", evt, ct),
            hub.Clients.Group(TicketsHub.ClinicGroup(ticket.ClinicId))
                .SendAsync("ticketEvent", evt, ct));
    }

    public Task QueueChangedAsync(int clinicId, int departmentId, CancellationToken ct = default)
    {
        var payload = new { type = "QueueChanged", clinicId, departmentId, timestamp = DateTime.UtcNow };
        return Task.WhenAll(
            hub.Clients.Group(TicketsHub.DepartmentGroup(departmentId)).SendAsync("queueChanged", payload, ct),
            hub.Clients.Group(TicketsHub.ClinicGroup(clinicId)).SendAsync("queueChanged", payload, ct));
    }

    /// <summary>"MED-104" -> "M E D, 1 0 4" para una lectura por voz más clara.</summary>
    private static string Spell(string code) =>
        string.Join(' ', code.Replace("-", " ").ToCharArray());
}

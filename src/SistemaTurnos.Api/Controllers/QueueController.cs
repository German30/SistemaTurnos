using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaTurnos.Api.Common;
using SistemaTurnos.Api.Contracts;
using SistemaTurnos.Api.Services;

namespace SistemaTurnos.Api.Controllers;

/// <summary>Panel profesional y motor de colas (CU-02, CU-03, RF-03, RF-05).</summary>
[ApiController]
[Route("api/queue")]
[Authorize(Roles = Roles.ClinicalStaff + "," + Roles.Reception)]
public sealed class QueueController(ITicketService tickets) : ControllerBase
{
    /// <summary>Cola del área ya ordenada por el motor de ponderación.</summary>
    [HttpGet("departments/{departmentId:int}")]
    public Task<IReadOnlyList<QueueEntryResponse>> Queue(int departmentId, CancellationToken ct) =>
        tickets.GetQueueAsync(departmentId, ct);

    /// <summary>Próximo turno que sería llamado (sin cambiar el estado).</summary>
    [HttpGet("departments/{departmentId:int}/next")]
    public async Task<ActionResult<QueueEntryResponse>> Next(int departmentId, CancellationToken ct)
    {
        var next = await tickets.PeekNextAsync(departmentId, ct);
        return next is null ? NoContent() : Ok(next);
    }

    /// <summary>"Llamar Siguiente": toma el turno con mayor puntaje y lo asigna a un puesto (CU-02).</summary>
    [HttpPost("departments/{departmentId:int}/call-next")]
    public Task<TicketJourneyResponse> CallNext(int departmentId, CallNextRequest request, CancellationToken ct) =>
        tickets.CallNextAsync(departmentId, request.ServicePointId, ct);

    /// <summary>"Re-llamar".</summary>
    [HttpPost("journeys/{journeyId:long}/recall")]
    public Task<TicketJourneyResponse> Recall(long journeyId, CancellationToken ct) =>
        tickets.RecallAsync(journeyId, ct);

    /// <summary>Inicia la atención (arranca el temporizador).</summary>
    [HttpPost("journeys/{journeyId:long}/start")]
    public Task<TicketJourneyResponse> Start(long journeyId, CancellationToken ct) =>
        tickets.StartAsync(journeyId, ct);

    /// <summary>Finaliza la etapa actual.</summary>
    [HttpPost("journeys/{journeyId:long}/complete")]
    public Task<TicketJourneyResponse> Complete(long journeyId, JourneyActionRequest? request, CancellationToken ct) =>
        tickets.CompleteAsync(journeyId, request?.Notes, ct);

    /// <summary>"Marcar Ausente" (alimenta la tasa de No-Show).</summary>
    [HttpPost("journeys/{journeyId:long}/absent")]
    public Task<TicketJourneyResponse> Absent(long journeyId, CancellationToken ct) =>
        tickets.MarkAbsentAsync(journeyId, ct);

    /// <summary>"Derivar a otra área": cierra la atención y crea sub-turnos vinculados (CU-03).</summary>
    [HttpPost("tickets/{ticketId:int}/derive")]
    public Task<TicketResponse> Derive(int ticketId, DeriveRequest request, CancellationToken ct) =>
        tickets.DeriveAsync(ticketId, request, ct);
}

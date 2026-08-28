using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaTurnos.Api.Common;
using SistemaTurnos.Api.Contracts;
using SistemaTurnos.Api.Services;

namespace SistemaTurnos.Api.Controllers;

[ApiController]
[Route("api/check-in")]
public sealed class CheckInController(ITicketService tickets) : ControllerBase
{
    /// <summary>
    /// Check-in de kiosco / recepción (CU-01, RF-01/RF-02). Identifica al paciente,
    /// evalúa prioridad, asigna el código secuencial y encola el turno.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = Roles.FrontDesk)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<ActionResult<CheckInResponse>> CheckIn(CheckInRequest request, CancellationToken ct)
    {
        var result = await tickets.CheckInAsync(request, ct);
        return CreatedAtAction("Get", "Tickets", new { id = result.Ticket.Id }, result);
    }
}

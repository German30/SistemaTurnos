using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaTurnos.Api.Common;
using SistemaTurnos.Api.Contracts;
using SistemaTurnos.Api.Services;

namespace SistemaTurnos.Api.Controllers;

[ApiController]
[Route("api/tickets")]
public sealed class TicketsController(ITicketService tickets) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = Roles.AnyStaff)]
    public Task<PagedResult<TicketResponse>> List([FromQuery] TicketListQuery query, CancellationToken ct) =>
        tickets.ListAsync(query, ct);

    [HttpGet("{id:int}")]
    [Authorize(Roles = Roles.AnyStaff)]
    public Task<TicketResponse> Get(int id, CancellationToken ct) => tickets.GetAsync(id, ct);

    /// <summary>Seguimiento público desde el celular (sin datos personales, RNF privacidad).</summary>
    [HttpGet("track/{code}")]
    [AllowAnonymous]
    public Task<TicketTrackingResponse> Track(string code, CancellationToken ct) =>
        tickets.TrackAsync(code, ct);

    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = Roles.FrontDesk)]
    public Task<TicketResponse> Cancel(int id, CancellationToken ct) => tickets.CancelAsync(id, ct);
}

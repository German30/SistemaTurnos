using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaTurnos.Api.Common;
using SistemaTurnos.Api.Contracts;
using SistemaTurnos.Api.Services;

namespace SistemaTurnos.Api.Controllers;

/// <summary>Farmacia: doble cola de preparación y entrega de recetas (RF-06).</summary>
[ApiController]
[Route("api/pharmacy")]
public sealed class PharmacyController(IPharmacyService pharmacy) : ControllerBase
{
    [HttpPost("journeys/{journeyId:long}/preparing")]
    [Authorize(Roles = Roles.Pharmacy)]
    public Task<TicketJourneyResponse> Preparing(long journeyId, CancellationToken ct) =>
        pharmacy.MarkPreparingAsync(journeyId, ct);

    [HttpPost("journeys/{journeyId:long}/ready")]
    [Authorize(Roles = Roles.Pharmacy)]
    public Task<TicketJourneyResponse> Ready(long journeyId, CancellationToken ct) =>
        pharmacy.MarkReadyAsync(journeyId, ct);

    [HttpPost("journeys/{journeyId:long}/deliver")]
    [Authorize(Roles = Roles.Pharmacy)]
    public Task<TicketJourneyResponse> Deliver(long journeyId, CancellationToken ct) =>
        pharmacy.MarkDeliveredAsync(journeyId, ct);

    /// <summary>Pantalla interna: recetas en preparación.</summary>
    [HttpGet("departments/{departmentId:int}/internal")]
    [Authorize(Roles = Roles.Pharmacy)]
    public Task<IReadOnlyList<PharmacyQueueItemResponse>> Internal(int departmentId, CancellationToken ct) =>
        pharmacy.InternalQueueAsync(departmentId, ct);

    /// <summary>Pantalla pública: recetas listas para recoger.</summary>
    [HttpGet("departments/{departmentId:int}/public")]
    [AllowAnonymous]
    public Task<IReadOnlyList<PharmacyQueueItemResponse>> Public(int departmentId, CancellationToken ct) =>
        pharmacy.PublicQueueAsync(departmentId, ct);
}

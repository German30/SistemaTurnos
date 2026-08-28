using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaTurnos.Api.Contracts;
using SistemaTurnos.Api.Services;

namespace SistemaTurnos.Api.Controllers;

/// <summary>
/// Endpoints de solo lectura para las pantallas de sala de espera (RF-04).
/// Anónimos por diseño; nunca exponen nombres completos (RNF privacidad).
/// </summary>
[ApiController]
[Route("api/displays")]
[AllowAnonymous]
public sealed class DisplaysController(IDisplayService displays) : ControllerBase
{
    [HttpGet("departments/{departmentId:int}/waiting-room")]
    public Task<WaitingRoomResponse> WaitingRoom(int departmentId, CancellationToken ct) =>
        displays.WaitingRoomAsync(departmentId, ct);

    [HttpGet("clinics/{clinicId:int}/summary")]
    public Task<ClinicSummaryResponse> ClinicSummary(int clinicId, CancellationToken ct) =>
        displays.ClinicSummaryAsync(clinicId, ct);
}

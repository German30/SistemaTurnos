using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaTurnos.Api.Common;
using SistemaTurnos.Api.Contracts;
using SistemaTurnos.Api.Services;

namespace SistemaTurnos.Api.Controllers;

/// <summary>Analítica operativa: TME, TMA y ausentismo (RF-07).</summary>
[ApiController]
[Route("api/reports")]
[Authorize(Roles = Roles.Admin)]
public sealed class ReportsController(IReportService reports) : ControllerBase
{
    /// <summary>Tiempo Medio de Espera por área.</summary>
    [HttpGet("waiting-times")]
    public Task<ReportEnvelope<WaitingTimeRow>> WaitingTimes([FromQuery] ReportFilter filter, CancellationToken ct) =>
        reports.WaitingTimesAsync(filter, ct);

    /// <summary>Tiempo Medio de Atención por área y profesional.</summary>
    [HttpGet("service-times")]
    public Task<ReportEnvelope<ServiceTimeRow>> ServiceTimes([FromQuery] ReportFilter filter, CancellationToken ct) =>
        reports.ServiceTimesAsync(filter, ct);

    /// <summary>Tasa de ausentismo (No-Show) por área y profesional.</summary>
    [HttpGet("no-show")]
    public Task<ReportEnvelope<NoShowRow>> NoShow([FromQuery] ReportFilter filter, CancellationToken ct) =>
        reports.NoShowAsync(filter, ct);
}

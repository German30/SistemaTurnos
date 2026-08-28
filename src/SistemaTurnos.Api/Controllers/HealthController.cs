using Microsoft.AspNetCore.Mvc;

namespace SistemaTurnos.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    /// <summary>Verifica que la API esté en línea.</summary>
    [HttpGet]
    public IActionResult Get() => Ok(new
    {
        status = "ok",
        service = "SistemaTurnos.Api",
        timestamp = DateTimeOffset.UtcNow
    });
}

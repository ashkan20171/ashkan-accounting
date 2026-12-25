using Microsoft.AspNetCore.Mvc;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController]
[Route("api/system")]
public sealed class SystemController : ControllerBase
{
    [HttpGet("info")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult GetInfo() => Ok(new
    {
        name = "Ashkan Accounting API",
        version = "0.1.0",
        environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production",
        capabilities = new[] { "companies", "fiscal-years", "chart-of-accounts", "journal-entries" }
    });
}

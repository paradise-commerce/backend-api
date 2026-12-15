using Api.Features.Health.Dtos;
using Api.Shared.Api;
using Microsoft.AspNetCore.Mvc;

namespace Api.Features.Health.Controllers;

[Route("api/health")]
public sealed class HealthController : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<HealthStatusResponse>(StatusCodes.Status200OK)]
    public ActionResult<HealthStatusResponse> Get()
    {
        return Ok(new HealthStatusResponse("ok", DateTime.UtcNow));
    }
}

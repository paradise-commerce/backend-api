using Api.Features.Drops.Dtos;
using Api.Features.Drops.Services;
using Api.Shared.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Features.Drops.Controllers;

[Route("api/drops")]
public sealed class DropsController(IDropsService dropsService) : ApiControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<DropDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DropDto>>> GetDrops(
        CancellationToken cancellationToken = default)
    {
        var response = await dropsService.GetDropsAsync(cancellationToken);
        return Ok(response);
    }

    [AllowAnonymous]
    [HttpGet("current")]
    [ProducesResponseType<DropDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DropDto>> GetCurrentDrop(
        CancellationToken cancellationToken = default)
    {
        var response = await dropsService.GetCurrentDropAsync(cancellationToken);
        return Ok(response);
    }

    [AllowAnonymous]
    [HttpGet("{idOrSlug}")]
    [ProducesResponseType<DropDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DropDto>> GetDrop(
        [FromRoute] string idOrSlug,
        CancellationToken cancellationToken = default)
    {
        var response = await dropsService.GetDropAsync(idOrSlug, cancellationToken);
        return Ok(response);
    }
}

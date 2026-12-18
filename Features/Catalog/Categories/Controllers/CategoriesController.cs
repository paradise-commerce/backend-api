using Api.Features.Catalog.Categories.Dtos;
using Api.Features.Catalog.Categories.Services;
using Api.Shared.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Features.Catalog.Categories.Controllers;

[Route("api/catalog")]
public sealed class CategoriesController(
    ICategoriesService categoriesService) : ApiControllerBase
{
    [AllowAnonymous]
    [HttpGet("categories")]
    [ProducesResponseType<IReadOnlyList<CategoryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> GetCategories(
        [FromQuery] Guid? parentId = null,
        [FromQuery] bool topLevelOnly = false,
        CancellationToken cancellationToken = default)
    {
        var response = await categoriesService.GetCategoriesAsync(parentId, topLevelOnly, cancellationToken);
        return Ok(response);
    }
}

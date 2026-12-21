using Api.Features.Categories.Dtos;
using Api.Features.Categories.Services;
using Api.Shared.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Features.Categories.Controllers;

[Route("api/categories")]
public sealed class CategoriesController(
    ICategoriesService categoriesService) : ApiControllerBase
{
    [AllowAnonymous]
    [HttpGet]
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

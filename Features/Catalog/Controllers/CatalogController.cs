using Api.Features.Catalog.Dtos;
using Api.Features.Catalog.Services;
using Api.Shared.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Features.Catalog.Controllers;

[Route("api/catalog")]
public sealed class CatalogController(ICatalogService catalogService) : ApiControllerBase
{
    [AllowAnonymous]
    [HttpGet("products")]
    [ProducesResponseType<PagedProductsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<PagedProductsResponse>> GetProducts(
        [FromQuery] ProductListQuery query,
        [FromHeader(Name = "X-Currency")] string? currency = null,
        CancellationToken cancellationToken = default)
    {
        var response = await catalogService.GetProductsAsync(query, currency, cancellationToken);
        return Ok(response);
    }

    [AllowAnonymous]
    [HttpGet("products/best-sellers")]
    [ProducesResponseType<IReadOnlyList<ProductListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IReadOnlyList<ProductListItemDto>>> GetBestSellers(
        [FromQuery] int limit = 6,
        [FromHeader(Name = "X-Currency")] string? currency = null,
        CancellationToken cancellationToken = default)
    {
        var response = await catalogService.GetBestSellersAsync(limit, currency, cancellationToken);
        return Ok(response);
    }

    [AllowAnonymous]
    [HttpGet("products/{idOrSlug}")]
    [ProducesResponseType<ProductDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ProductDetailsDto>> GetProduct(
        [FromRoute] string idOrSlug,
        [FromHeader(Name = "X-Currency")] string? currency = null,
        CancellationToken cancellationToken = default)
    {
        var response = await catalogService.GetProductAsync(idOrSlug, currency, cancellationToken);
        return Ok(response);
    }

    [AllowAnonymous]
    [HttpGet("products/{idOrSlug}/price")]
    [ProducesResponseType<ProductPriceItemDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ProductPriceItemDto>> GetProductPrice(
        [FromRoute] string idOrSlug,
        [FromHeader(Name = "X-Currency")] string? currency = null,
        CancellationToken cancellationToken = default)
    {
        var response = await catalogService.GetProductPriceAsync(idOrSlug, currency, cancellationToken);
        return Ok(response);
    }

    [AllowAnonymous]
    [HttpGet("prices")]
    [ProducesResponseType<CatalogPricesResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<CatalogPricesResponse>> GetPrices(
        [FromQuery] ProductPriceQuery query,
        [FromHeader(Name = "X-Currency")] string? currency = null,
        CancellationToken cancellationToken = default)
    {
        var response = await catalogService.GetPricesAsync(query, currency, cancellationToken);
        return Ok(response);
    }
}

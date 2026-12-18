using Api.Features.Currencies.Dtos;
using Api.Features.Currencies.Services;
using Api.Shared.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Features.Currencies.Controllers;

[Route("api/currencies")]
public sealed class CurrenciesController(
    ICurrencyService currencyService) : ApiControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType<AvailableCurrenciesResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AvailableCurrenciesResponse>> GetCurrencies(
        CancellationToken cancellationToken = default)
    {
        var response = await currencyService.GetAvailableCurrenciesAsync(cancellationToken);
        return Ok(response);
    }
}

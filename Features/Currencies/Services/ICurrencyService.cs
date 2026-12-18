using Api.Features.Currencies.Dtos;

namespace Api.Features.Currencies.Services;

public interface ICurrencyService
{
    Task<CurrencyContext> GetContextAsync(
        string? requestedCurrencyHeader,
        CancellationToken cancellationToken = default);

    Task<AvailableCurrenciesResponse> GetAvailableCurrenciesAsync(
        CancellationToken cancellationToken = default);
}
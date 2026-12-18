namespace Api.Features.Currencies.Dtos;

public sealed record CurrencyRateDto(
    string Code,
    string Symbol,
    decimal RateToBase,
    bool IsBase);

public sealed record AvailableCurrenciesResponse(
    string BaseCurrency,
    DateTime? LastSyncedAtUtc,
    IReadOnlyList<CurrencyRateDto> Currencies);

namespace Api.Features.Currencies.Dtos;

public sealed record MoneyDto(
    decimal Amount,
    decimal? CompareAtAmount,
    string Currency,
    string Symbol,
    decimal BaseAmount,
    string BaseCurrency);

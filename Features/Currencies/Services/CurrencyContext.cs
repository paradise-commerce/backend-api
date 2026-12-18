using Api.Features.Currencies.Dtos;

namespace Api.Features.Currencies.Services;

public sealed record CurrencyContext(
    string BaseCurrency,
    string TargetCurrency,
    string Symbol,
    decimal ConversionMultiplier,
    decimal InverseMultiplier)
{
    public MoneyDto Convert(decimal baseAmount, decimal? baseCompareAtAmount = null)
    {
        var convertedAmount = Math.Round(baseAmount * ConversionMultiplier, 2, MidpointRounding.AwayFromZero);
        decimal? convertedCompareAt = baseCompareAtAmount.HasValue
            ? Math.Round(baseCompareAtAmount.Value * ConversionMultiplier, 2, MidpointRounding.AwayFromZero)
            : null;

        return new MoneyDto(
            Amount: convertedAmount,
            CompareAtAmount: convertedCompareAt,
            Currency: TargetCurrency,
            Symbol: Symbol,
            BaseAmount: Math.Round(baseAmount, 2, MidpointRounding.AwayFromZero),
            BaseCurrency: BaseCurrency);
    }

    public decimal ToBaseAmount(decimal targetAmount) =>
        Math.Round(targetAmount * InverseMultiplier, 2, MidpointRounding.AwayFromZero);
}
using Api.Features.Currencies.Dtos;
using Api.Features.Currencies.Options;
using Api.Shared.Domain;
using Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Api.Features.Currencies.Services;

internal sealed class CurrencyService(
    AppDbContext dbContext,
    IExchangeRateSyncService exchangeRateSyncService,
    IOptions<ExchangeRateOptions> exchangeRateOptions,
    ILogger<CurrencyService> logger) : ICurrencyService
{
    private const string NbuQuoteCurrency = "UAH";

    private static readonly IReadOnlyDictionary<string, string> CurrencySymbols =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["UAH"] = "₴",
            ["USD"] = "$",
            ["EUR"] = "€",
            ["PLN"] = "zł",
            ["GBP"] = "£"
        };

    public async Task<CurrencyContext> GetContextAsync(
        string? requestedCurrencyHeader,
        CancellationToken cancellationToken = default)
    {
        var baseCurrency = NormalizeCurrency(exchangeRateOptions.Value.BaseCurrency, "UAH");
        var targetCurrency = string.IsNullOrWhiteSpace(requestedCurrencyHeader)
            ? baseCurrency
            : NormalizeAndValidateCurrency(requestedCurrencyHeader, baseCurrency);

        if (string.Equals(targetCurrency, baseCurrency, StringComparison.OrdinalIgnoreCase))
        {
            return new CurrencyContext(
                baseCurrency,
                targetCurrency,
                GetSymbol(targetCurrency),
                1m,
                1m);
        }

        var rateToUahMap = await LoadRatesAsync(cancellationToken);

        var hasTarget = string.Equals(targetCurrency, NbuQuoteCurrency, StringComparison.OrdinalIgnoreCase) ||
                        rateToUahMap.ContainsKey(targetCurrency);
        var hasBase = string.Equals(baseCurrency, NbuQuoteCurrency, StringComparison.OrdinalIgnoreCase) ||
                      rateToUahMap.ContainsKey(baseCurrency);

        if (!hasTarget || !hasBase)
        {
            try
            {
                await exchangeRateSyncService.SyncAsync(cancellationToken);
                rateToUahMap = await LoadRatesAsync(cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "On-demand exchange rate sync failed for {Currency}.", targetCurrency);
            }
        }

        var targetUahRate = ResolveUahRate(targetCurrency, rateToUahMap);
        var baseUahRate = ResolveUahRate(baseCurrency, rateToUahMap);

        var conversionMultiplier = baseUahRate / targetUahRate;
        var inverseMultiplier = targetUahRate / baseUahRate;

        return new CurrencyContext(
            baseCurrency,
            targetCurrency,
            GetSymbol(targetCurrency),
            conversionMultiplier,
            inverseMultiplier);
    }

    public async Task<AvailableCurrenciesResponse> GetAvailableCurrenciesAsync(
        CancellationToken cancellationToken = default)
    {
        var baseCurrency = NormalizeCurrency(exchangeRateOptions.Value.BaseCurrency, "UAH");
        var rates = await dbContext.ExchangeRates
            .AsNoTracking()
            .Where(er => er.BaseCurrency == NbuQuoteCurrency)
            .OrderBy(er => er.CurrencyCode)
            .ToListAsync(cancellationToken);

        var rateMap = rates.ToDictionary(r => r.CurrencyCode, r => r.RateToBase, StringComparer.OrdinalIgnoreCase);
        var baseToUah = string.Equals(baseCurrency, NbuQuoteCurrency, StringComparison.OrdinalIgnoreCase)
            ? 1m
            : rateMap.GetValueOrDefault(baseCurrency);

        var supported = exchangeRateOptions.Value.SupportedCurrencies
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim().ToUpperInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (!supported.Contains(baseCurrency, StringComparer.OrdinalIgnoreCase))
        {
            supported.Insert(0, baseCurrency);
        }

        var currencies = new List<CurrencyRateDto>(supported.Count);
        foreach (var code in supported)
        {
            if (string.Equals(code, baseCurrency, StringComparison.OrdinalIgnoreCase))
            {
                currencies.Add(new CurrencyRateDto(code, GetSymbol(code), 1m, IsBase: true));
                continue;
            }

            decimal? rateToBase = null;
            if (baseToUah > 0)
            {
                if (string.Equals(code, NbuQuoteCurrency, StringComparison.OrdinalIgnoreCase))
                {
                    rateToBase = Math.Round(1m / baseToUah, 6, MidpointRounding.AwayFromZero);
                }
                else if (rateMap.TryGetValue(code, out var codeToUah) && codeToUah > 0)
                {
                    rateToBase = Math.Round(codeToUah / baseToUah, 6, MidpointRounding.AwayFromZero);
                }
            }

            if (rateToBase.HasValue)
            {
                currencies.Add(new CurrencyRateDto(code, GetSymbol(code), rateToBase.Value, IsBase: false));
            }
        }

        DateTime? lastSyncedAt = rates.Count > 0 ? rates.Max(r => r.FetchedAtUtc) : null;

        return new AvailableCurrenciesResponse(baseCurrency, lastSyncedAt, currencies);
    }

    private string NormalizeAndValidateCurrency(string rawCurrency, string baseCurrency)
    {
        var normalized = rawCurrency.Trim().ToUpperInvariant();
        if (normalized.Length != 3 || !normalized.All(char.IsLetter))
        {
            throw new DomainException(
                $"Currency code '{rawCurrency}' is not a valid 3-letter ISO 4217 code.",
                StatusCodes.Status400BadRequest,
                "Invalid currency",
                "invalid_currency");
        }

        var supported = exchangeRateOptions.Value.SupportedCurrencies;
        if (supported.Length > 0 &&
            !string.Equals(normalized, baseCurrency, StringComparison.OrdinalIgnoreCase) &&
            !supported.Contains(normalized, StringComparer.OrdinalIgnoreCase))
        {
            throw new DomainException(
                $"Currency '{normalized}' is not supported.",
                StatusCodes.Status400BadRequest,
                "Unsupported currency",
                "unsupported_currency");
        }

        return normalized;
    }

    private async Task<Dictionary<string, decimal>> LoadRatesAsync(CancellationToken cancellationToken)
    {
        return await dbContext.ExchangeRates
            .AsNoTracking()
            .Where(er => er.BaseCurrency == NbuQuoteCurrency)
            .ToDictionaryAsync(er => er.CurrencyCode, er => er.RateToBase, StringComparer.OrdinalIgnoreCase, cancellationToken);
    }

    private static decimal ResolveUahRate(string currencyCode, IReadOnlyDictionary<string, decimal> rateToUahMap)
    {
        if (string.Equals(currencyCode, NbuQuoteCurrency, StringComparison.OrdinalIgnoreCase))
        {
            return 1m;
        }

        if (rateToUahMap.TryGetValue(currencyCode, out var rate) && rate > 0)
        {
            return rate;
        }

        throw new DomainException(
            $"Exchange rate for currency '{currencyCode}' is currently unavailable.",
            StatusCodes.Status503ServiceUnavailable,
            "Exchange rate unavailable",
            "exchange_rate_unavailable");
    }

    private static string NormalizeCurrency(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim().ToUpperInvariant();

    private static string GetSymbol(string code) =>
        CurrencySymbols.TryGetValue(code, out var symbol) ? symbol : code;
}

using System.Globalization;
using System.Text.Json.Serialization;
using Api.Features.Currencies.Options;
using Microsoft.Extensions.Options;

namespace Api.Features.Currencies.Services;

internal sealed class NbuExchangeRateProvider(
    HttpClient httpClient,
    IOptions<ExchangeRateOptions> exchangeRateOptions,
    ILogger<NbuExchangeRateProvider> logger) : IExchangeRateProvider
{
    public async Task<IReadOnlyList<ExternalExchangeRate>> FetchRatesAsync(CancellationToken cancellationToken = default)
    {
        var options = exchangeRateOptions.Value;
        var items = await httpClient.GetFromJsonAsync<List<NbuRateItem>>(options.NbuApiUrl, cancellationToken);

        if (items is null || items.Count == 0)
        {
            logger.LogWarning("NBU exchange rate API returned an empty payload.");
            return [];
        }

        var fallbackDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var results = new List<ExternalExchangeRate>(items.Count);

        foreach (var item in items)
        {
            if (string.IsNullOrWhiteSpace(item.CurrencyCode) || item.Rate <= 0)
            {
                continue;
            }

            var code = item.CurrencyCode.Trim().ToUpperInvariant();
            if (code.Length != 3)
            {
                continue;
            }

            var rateDate = DateOnly.TryParseExact(
                item.ExchangeDate,
                "dd.MM.yyyy",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedDate)
                ? parsedDate
                : fallbackDate;

            results.Add(new ExternalExchangeRate(code, item.Rate, rateDate, options.ProviderName));
        }

        return results;
    }

    private sealed record NbuRateItem(
        [property: JsonPropertyName("cc")] string? CurrencyCode,
        [property: JsonPropertyName("rate")] decimal Rate,
        [property: JsonPropertyName("exchangedate")] string? ExchangeDate);
}

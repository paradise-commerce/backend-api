using Api.Features.Currencies.Entities;
using Api.Features.Currencies.Options;
using Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Api.Features.Currencies.Services;

internal interface IExchangeRateSyncService
{
    Task<bool> NeedsSyncAsync(TimeSpan maxAge, CancellationToken cancellationToken = default);

    Task<int> SyncAsync(CancellationToken cancellationToken = default);
}

internal sealed class ExchangeRateSyncService(
    AppDbContext dbContext,
    IExchangeRateProvider provider,
    IOptions<ExchangeRateOptions> exchangeRateOptions,
    ILogger<ExchangeRateSyncService> logger) : IExchangeRateSyncService
{
    private const string NbuQuoteCurrency = "UAH";
    private static readonly SemaphoreSlim SyncLock = new(1, 1);

    public async Task<bool> NeedsSyncAsync(TimeSpan maxAge, CancellationToken cancellationToken = default)
    {
        var latestFetch = await dbContext.ExchangeRates
            .AsNoTracking()
            .Where(er => er.BaseCurrency == NbuQuoteCurrency)
            .MaxAsync(er => (DateTime?)er.FetchedAtUtc, cancellationToken);

        return latestFetch is null || DateTime.UtcNow - latestFetch.Value >= maxAge;
    }

    public async Task<int> SyncAsync(CancellationToken cancellationToken = default)
    {
        await SyncLock.WaitAsync(cancellationToken);
        try
        {
            var fetchedRates = await provider.FetchRatesAsync(cancellationToken);
            if (fetchedRates.Count == 0)
            {
                return 0;
            }

            var supported = exchangeRateOptions.Value.SupportedCurrencies
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim().ToUpperInvariant())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var filtered = fetchedRates
                .Where(r => r.CurrencyCode != NbuQuoteCurrency &&
                            (supported.Count == 0 || supported.Contains(r.CurrencyCode)))
                .GroupBy(r => r.CurrencyCode, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList();

            if (filtered.Count == 0)
            {
                return 0;
            }

            var existingByCode = await dbContext.ExchangeRates
                .Where(er => er.BaseCurrency == NbuQuoteCurrency)
                .ToDictionaryAsync(er => er.CurrencyCode, StringComparer.OrdinalIgnoreCase, cancellationToken);

            var utcNow = DateTime.UtcNow;

            foreach (var rate in filtered)
            {
                if (existingByCode.TryGetValue(rate.CurrencyCode, out var entity))
                {
                    entity.RateToBase = rate.RateToUah;
                    entity.Source = rate.Source;
                    entity.RateDate = rate.RateDate;
                    entity.FetchedAtUtc = utcNow;
                }
                else
                {
                    dbContext.ExchangeRates.Add(new ExchangeRate
                    {
                        BaseCurrency = NbuQuoteCurrency,
                        CurrencyCode = rate.CurrencyCode,
                        RateToBase = rate.RateToUah,
                        Source = rate.Source,
                        RateDate = rate.RateDate,
                        FetchedAtUtc = utcNow
                    });
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Synced {Count} exchange rates from {Provider}.",
                filtered.Count, exchangeRateOptions.Value.ProviderName);

            return filtered.Count;
        }
        finally
        {
            SyncLock.Release();
        }
    }
}

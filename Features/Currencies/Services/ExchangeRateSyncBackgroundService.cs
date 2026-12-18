using Api.Features.Currencies.Options;
using Microsoft.Extensions.Options;

namespace Api.Features.Currencies.Services;

internal sealed class ExchangeRateSyncBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<ExchangeRateOptions> exchangeRateOptions,
    ILogger<ExchangeRateSyncBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var options = exchangeRateOptions.Value;
        if (!options.Enabled)
        {
            logger.LogInformation("Exchange rate background sync is disabled.");
            return;
        }

        var intervalHours = Math.Clamp(options.RefreshIntervalHours, 1, 24);
        var refreshInterval = TimeSpan.FromHours(intervalHours);
        var retryDelay = TimeSpan.FromSeconds(Math.Clamp(options.StartupRetryDelaySeconds, 10, 3600));

        var hasRates = await TrySyncIfNeededAsync(refreshInterval, stoppingToken);

        using var timer = new PeriodicTimer(refreshInterval);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!hasRates)
                {
                    await Task.Delay(retryDelay, stoppingToken);
                    hasRates = await TrySyncAsync(stoppingToken);
                }
                else
                {
                    if (!await timer.WaitForNextTickAsync(stoppingToken))
                    {
                        break;
                    }

                    await TrySyncAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Unexpected error in exchange rate background sync loop.");
            }
        }
    }

    private async Task<bool> TrySyncIfNeededAsync(TimeSpan refreshInterval, CancellationToken stoppingToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var syncService = scope.ServiceProvider.GetRequiredService<IExchangeRateSyncService>();

            if (!await syncService.NeedsSyncAsync(refreshInterval, stoppingToken))
            {
                return true;
            }

            return await syncService.SyncAsync(stoppingToken) > 0;
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return false;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Initial exchange rate sync failed; will retry.");
            return false;
        }
    }

    private async Task<bool> TrySyncAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var syncService = scope.ServiceProvider.GetRequiredService<IExchangeRateSyncService>();
            return await syncService.SyncAsync(stoppingToken) > 0;
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return false;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Scheduled exchange rate sync failed; retaining cached rates.");
            return false;
        }
    }
}

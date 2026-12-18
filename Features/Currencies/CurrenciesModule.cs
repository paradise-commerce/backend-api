using Api.Features.Currencies.Services;
using Api.Features.Currencies.Options;

namespace Api.Features.Currencies;

public static class CurrenciesModule
{
    public static IServiceCollection AddCurrenciesModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<ExchangeRateOptions>(configuration.GetSection(ExchangeRateOptions.SectionName));
        services.PostConfigure<ExchangeRateOptions>(options =>
        {
            var envBaseCurrency = configuration["BASE_CURRENCY"];
            if (string.IsNullOrWhiteSpace(configuration["Currencies:BaseCurrency"]) ||
                (!string.IsNullOrWhiteSpace(envBaseCurrency) &&
                 string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CURRENCIES__BASECURRENCY"))))
            {
                if (!string.IsNullOrWhiteSpace(envBaseCurrency))
                {
                    options.BaseCurrency = envBaseCurrency.Trim().ToUpperInvariant();
                }
            }

            options.BaseCurrency = string.IsNullOrWhiteSpace(options.BaseCurrency)
                ? "UAH"
                : options.BaseCurrency.Trim().ToUpperInvariant();
        });

        var exchangeRateOptions = configuration.GetSection(ExchangeRateOptions.SectionName).Get<ExchangeRateOptions>() ?? new ExchangeRateOptions();

        services.AddHttpClient<IExchangeRateProvider, NbuExchangeRateProvider>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(Math.Clamp(exchangeRateOptions.HttpTimeoutSeconds, 5, 120));
        });

        services.AddScoped<IExchangeRateSyncService, ExchangeRateSyncService>();
        services.AddScoped<ICurrencyService, CurrencyService>();

        services.AddHostedService<ExchangeRateSyncBackgroundService>();

        return services;
    }
}

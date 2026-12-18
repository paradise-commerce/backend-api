namespace Api.Features.Currencies.Options;

public sealed class ExchangeRateOptions
{
    public const string SectionName = "Currencies";

    public string BaseCurrency { get; set; } = "UAH";

    public bool Enabled { get; set; } = true;

    public string ProviderName { get; set; } = "NBU";

    public string NbuApiUrl { get; set; } = "https://bank.gov.ua/NBUStatService/v1/statdirectory/exchange?json";

    public int RefreshIntervalHours { get; set; } = 1;

    public int StartupRetryDelaySeconds { get; set; } = 60;

    public int HttpTimeoutSeconds { get; set; } = 15;

    public string[] SupportedCurrencies { get; set; } = ["UAH", "USD", "EUR", "PLN", "GBP"];
}

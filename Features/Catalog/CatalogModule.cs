using Api.Features.Catalog.Services;

namespace Api.Features.Catalog;

public static class CatalogModule
{
    public static IServiceCollection AddCatalogModule(
        this IServiceCollection services)
    {
        services.AddScoped<IBestSellersStrategy, RandomCurrentDropBestSellersStrategy>();
        services.AddScoped<ICatalogService, CatalogService>();

        return services;
    }
}

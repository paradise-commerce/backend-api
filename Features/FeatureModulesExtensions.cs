using Api.Features.Auth;
using Api.Features.Cart;
using Api.Features.Catalog;
using Api.Features.Favorites;
using Api.Features.Health;
using Api.Features.Orders;
using Api.Features.Profile;

namespace Api.Features;

/// <summary>
/// Registers all vertical feature modules in the DI container.
/// </summary>
public static class FeatureModulesExtensions
{
    public static IServiceCollection AddFeatureModules(this IServiceCollection services)
    {
        services
            .AddHealthModule()
            .AddAuthModule()
            .AddCatalogModule()
            .AddCartModule()
            .AddFavoritesModule()
            .AddOrdersModule()
            .AddProfileModule();

        return services;
    }
}

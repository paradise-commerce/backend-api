using Api.Features.Categories.Services;

namespace Api.Features.Categories;

public static class CategoriesModule
{
    public static IServiceCollection AddCategoriesModule(
        this IServiceCollection services)
    {
        services.AddScoped<ICategoriesService, CategoriesService>();

        return services;
    }
}

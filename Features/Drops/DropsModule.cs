using Api.Features.Drops.Services;

namespace Api.Features.Drops;

public static class DropsModule
{
    public static IServiceCollection AddDropsModule(
        this IServiceCollection services)
    {
        services.AddScoped<IDropsService, DropsService>();

        return services;
    }
}

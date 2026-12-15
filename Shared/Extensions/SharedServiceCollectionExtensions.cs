using Api.Shared.Api;

namespace Api.Shared.Extensions;

/// <summary>
/// Registers cross-cutting shared services and middleware.
/// </summary>
public static class SharedServiceCollectionExtensions
{
    public static IServiceCollection AddSharedServices(this IServiceCollection services)
    {
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();

        return services;
    }

    public static WebApplication UseSharedPipeline(this WebApplication app)
    {
        app.UseExceptionHandler();

        return app;
    }
}

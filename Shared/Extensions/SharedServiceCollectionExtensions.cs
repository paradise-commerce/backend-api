using Api.Shared.Api;
using Api.Shared.Auth;
using Api.Shared.Persistence;
using Api.Shared.Storage;
using Microsoft.EntityFrameworkCore;

namespace Api.Shared.Extensions;

/// <summary>
/// Registers cross-cutting shared services and middleware.
/// </summary>
public static class SharedServiceCollectionExtensions
{
    public static IServiceCollection AddSharedServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddMemoryCache();

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();

        services.AddSingleton<AuditableEntitySaveChangesInterceptor>();
        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");

            options
                .UseNpgsql(connectionString)
                .AddInterceptors(serviceProvider.GetRequiredService<AuditableEntitySaveChangesInterceptor>())
                .UseSeeding((context, _) => CatalogSeederHelper.Seed((AppDbContext)context))
                .UseAsyncSeeding((context, _, cancellationToken) =>
                    CatalogSeederHelper.SeedAsync((AppDbContext)context, cancellationToken));
        });

        services.Configure<CloudinaryOptions>(configuration.GetSection(CloudinaryOptions.SectionName));
        services.AddSingleton<IMediaStorageService, CloudinaryMediaStorageService>();

        return services;
    }

    public static WebApplication UseSharedPipeline(this WebApplication app)
    {
        app.UseExceptionHandler();

        return app;
    }
}

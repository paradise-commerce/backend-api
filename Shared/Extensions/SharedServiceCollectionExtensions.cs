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
                .UseSeeding((context, _) =>
                {
                    var appContext = (AppDbContext)context;
                    if (appContext.Categories.Any() || appContext.Products.Any()) return;

                    var seedData = BogusCatalogGenerator.GenerateCatalog();
                    appContext.Categories.AddRange(seedData.Categories);
                    appContext.Drops.AddRange(seedData.Drops);
                    appContext.Products.AddRange(seedData.Products);
                    appContext.SaveChanges();
                })
                .UseAsyncSeeding(async (context, _, cancellationToken) =>
                {
                    var appContext = (AppDbContext)context;
                    if (await appContext.Categories.AnyAsync(cancellationToken) ||
                        await appContext.Products.AnyAsync(cancellationToken)) return;

                    var seedData = BogusCatalogGenerator.GenerateCatalog();
                    await appContext.Categories.AddRangeAsync(seedData.Categories, cancellationToken);
                    await appContext.Drops.AddRangeAsync(seedData.Drops, cancellationToken);
                    await appContext.Products.AddRangeAsync(seedData.Products, cancellationToken);
                    await appContext.SaveChangesAsync(cancellationToken);
                });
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

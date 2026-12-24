using Microsoft.EntityFrameworkCore;

namespace Api.Shared.Persistence;

internal static class CatalogSeederHelper
{
    public static void Seed(AppDbContext context)
    {
        if (context.Categories.Any() || context.Products.Any())
        {
            return;
        }

        var seedData = BogusCatalogGenerator.GenerateCatalog();
        context.Categories.AddRange(seedData.Categories);
        context.Drops.AddRange(seedData.Drops);
        context.Products.AddRange(seedData.Products);
        context.SaveChanges();
    }

    public static async Task SeedAsync(AppDbContext context, CancellationToken cancellationToken = default)
    {
        if (await context.Categories.AnyAsync(cancellationToken) ||
            await context.Products.AnyAsync(cancellationToken))
        {
            return;
        }

        var seedData = BogusCatalogGenerator.GenerateCatalog();
        await context.Categories.AddRangeAsync(seedData.Categories, cancellationToken);
        await context.Drops.AddRangeAsync(seedData.Drops, cancellationToken);
        await context.Products.AddRangeAsync(seedData.Products, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }
}

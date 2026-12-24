using Api.Features.Auth.Entities;
using Api.Features.Catalog.Entities;
using Api.Features.Categories.Entities;
using Api.Features.Currencies.Entities;
using Api.Features.Drops.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Api.Shared.Persistence;

/// <summary>
/// Shared EF Core database context across feature modules, backed by ASP.NET Core Identity.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<User, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<RefreshToken>   RefreshTokens   => Set<RefreshToken>();
    public DbSet<ExternalLogin>  ExternalLogins  => Set<ExternalLogin>();
    public DbSet<GuestSession>   GuestSessions   => Set<GuestSession>();
    public DbSet<AdminAuditLog>  AdminAuditLogs  => Set<AdminAuditLog>();

    public DbSet<Category>            Categories           => Set<Category>();
    public DbSet<Product>             Products             => Set<Product>();
    public DbSet<ProductCategory>     ProductCategories    => Set<ProductCategory>();
    public DbSet<ProductPrice>        ProductPrices        => Set<ProductPrice>();
    public DbSet<ProductColorVariant> ProductColorVariants => Set<ProductColorVariant>();
    public DbSet<ProductStockItem>    ProductStockItems    => Set<ProductStockItem>();
    public DbSet<Drop>                Drops                => Set<Drop>();
    public DbSet<ProductDrop>         ProductDrops         => Set<ProductDrop>();
    public DbSet<ExchangeRate>        ExchangeRates        => Set<ExchangeRate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}

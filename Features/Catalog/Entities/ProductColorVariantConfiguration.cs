using Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Features.Catalog.Entities;

internal sealed class ProductColorVariantConfiguration : IEntityTypeConfiguration<ProductColorVariant>
{
    public void Configure(EntityTypeBuilder<ProductColorVariant> builder)
    {
        builder.ToTable("product_color_variants", table =>
        {
            table.HasCheckConstraint(
                "CK_product_color_variants_override_price_non_negative",
                "\"OverridePriceAmount\" IS NULL OR \"OverridePriceAmount\" >= 0");
            table.HasCheckConstraint(
                "CK_product_color_variants_override_compare_at_non_negative",
                "\"OverrideCompareAtPriceAmount\" IS NULL OR \"OverrideCompareAtPriceAmount\" >= 0");
        });

        builder.HasKey(cv => cv.Id);

        builder.Property(cv => cv.Code)
            .HasMaxLength(64);

        builder.OwnsOne(cv => cv.Name, nb =>
        {
            nb.ToJson();
            nb.Property(n => n.En).HasJsonPropertyName("en").HasMaxLength(120);
            nb.Property(n => n.Uk).HasJsonPropertyName("uk").HasMaxLength(120);
        });
        builder.Navigation(cv => cv.Name).IsRequired();

        builder.Property(cv => cv.Hex)
            .HasMaxLength(9)
            .IsRequired();

        builder.Property(cv => cv.Images)
            .HasJsonbConversion()
            .IsRequired();

        builder.Property(cv => cv.OverridePriceAmount)
            .HasPrecision(18, 2);

        builder.Property(cv => cv.OverrideCompareAtPriceAmount)
            .HasPrecision(18, 2);

        builder.Property(cv => cv.IsActive)
            .HasDefaultValue(true);

        builder.HasIndex(cv => new { cv.ProductId, cv.SortOrder });

        builder.HasOne(cv => cv.Product)
            .WithMany(p => p.ColorVariants)
            .HasForeignKey(cv => cv.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

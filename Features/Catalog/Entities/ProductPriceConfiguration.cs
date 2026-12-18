using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Features.Catalog.Entities;

internal sealed class ProductPriceConfiguration : IEntityTypeConfiguration<ProductPrice>
{
    public void Configure(EntityTypeBuilder<ProductPrice> builder)
    {
        builder.ToTable("product_prices", table =>
        {
            table.HasCheckConstraint("CK_product_prices_amount_non_negative", "\"Amount\" >= 0");
            table.HasCheckConstraint(
                "CK_product_prices_compare_at_non_negative",
                "\"CompareAtAmount\" IS NULL OR \"CompareAtAmount\" >= 0");
        });

        builder.HasKey(pp => pp.Id);

        builder.Property(pp => pp.Amount)
            .HasPrecision(18, 2);

        builder.Property(pp => pp.CompareAtAmount)
            .HasPrecision(18, 2);

        builder.Property(pp => pp.CurrencyCode)
            .HasMaxLength(3)
            .IsRequired();

        builder.Property(pp => pp.IsActive)
            .HasDefaultValue(true);

        builder.HasIndex(pp => pp.ProductId)
            .IsUnique()
            .HasFilter("\"IsActive\" = true");

        builder.HasOne(pp => pp.Product)
            .WithMany(p => p.Prices)
            .HasForeignKey(pp => pp.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

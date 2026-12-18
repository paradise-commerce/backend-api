using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Features.Catalog.Entities;

internal sealed class ProductStockItemConfiguration : IEntityTypeConfiguration<ProductStockItem>
{
    public void Configure(EntityTypeBuilder<ProductStockItem> builder)
    {
        builder.ToTable("product_stock_items", table =>
        {
            table.HasCheckConstraint("CK_product_stock_items_qty_non_negative", "\"QuantityInStock\" >= 0");
            table.HasCheckConstraint("CK_product_stock_items_reserved_non_negative", "\"ReservedQuantity\" >= 0");
        });

        builder.HasKey(si => si.Id);

        builder.Property(si => si.SizeLabel)
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(si => si.Sku)
            .HasMaxLength(64)
            .IsRequired();

        builder.HasIndex(si => si.Sku)
            .IsUnique();

        builder.Property(si => si.Barcode)
            .HasMaxLength(64);

        builder.Property(si => si.IsActive)
            .HasDefaultValue(true);

        builder.Ignore(si => si.AvailableQuantity);
        builder.Ignore(si => si.IsAvailable);

        builder.HasIndex(si => new { si.ColorVariantId, si.SizeLabel })
            .IsUnique();

        builder.HasIndex(si => new { si.ColorVariantId, si.SizeSortOrder });

        builder.HasOne(si => si.ColorVariant)
            .WithMany(cv => cv.StockItems)
            .HasForeignKey(si => si.ColorVariantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

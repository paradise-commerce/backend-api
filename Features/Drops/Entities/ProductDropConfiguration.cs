using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Features.Drops.Entities;

internal sealed class ProductDropConfiguration : IEntityTypeConfiguration<ProductDrop>
{
    public void Configure(EntityTypeBuilder<ProductDrop> builder)
    {
        builder.ToTable("product_drops");

        builder.HasKey(pd => new { pd.ProductId, pd.DropId });

        builder.HasOne(pd => pd.Product)
            .WithMany(p => p.ProductDrops)
            .HasForeignKey(pd => pd.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(pd => pd.Drop)
            .WithMany(d => d.ProductDrops)
            .HasForeignKey(pd => pd.DropId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(pd => pd.DropId);
    }
}

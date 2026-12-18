using Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Features.Catalog.Entities;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Slug)
            .HasMaxLength(160)
            .IsRequired();

        builder.HasIndex(p => p.Slug)
            .IsUnique();

        builder.Property(p => p.Sku)
            .HasMaxLength(64);

        builder.HasIndex(p => p.Sku)
            .IsUnique()
            .HasFilter("\"Sku\" IS NOT NULL");

        builder.OwnsOne(p => p.Title, nb =>
        {
            nb.ToJson();
            nb.Property(t => t.En).HasJsonPropertyName("en").HasMaxLength(250);
            nb.Property(t => t.Uk).HasJsonPropertyName("uk").HasMaxLength(250);
        });
        builder.Navigation(p => p.Title).IsRequired();

        builder.OwnsOne(p => p.Description, nb =>
        {
            nb.ToJson();
            nb.Property(d => d.En).HasJsonPropertyName("en").HasMaxLength(4000);
            nb.Property(d => d.Uk).HasJsonPropertyName("uk").HasMaxLength(4000);
        });

        builder.Property(p => p.Attributes)
            .HasJsonbConversion()
            .IsRequired();

        builder.Property(p => p.IsActive)
            .HasDefaultValue(true);

        builder.HasIndex(p => new { p.IsActive, p.IsFeatured, p.SortOrder });
    }
}

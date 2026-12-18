using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Features.Catalog.Categories.Entities;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Slug)
            .HasMaxLength(120)
            .IsRequired();

        builder.HasIndex(c => c.Slug)
            .IsUnique();

        builder.OwnsOne(c => c.Name, nb =>
        {
            nb.ToJson();
            nb.Property(n => n.En).HasJsonPropertyName("en").HasMaxLength(200);
            nb.Property(n => n.Uk).HasJsonPropertyName("uk").HasMaxLength(200);
        });
        builder.Navigation(c => c.Name).IsRequired();

        builder.OwnsOne(c => c.Description, nb =>
        {
            nb.ToJson();
            nb.Property(d => d.En).HasJsonPropertyName("en").HasMaxLength(2000);
            nb.Property(d => d.Uk).HasJsonPropertyName("uk").HasMaxLength(2000);
        });

        builder.Property(c => c.ImageUrl)
            .HasMaxLength(512);

        builder.Property(c => c.IsActive)
            .HasDefaultValue(true);

        builder.HasIndex(c => new { c.IsActive, c.SortOrder });

        builder.HasOne(c => c.Parent)
            .WithMany(c => c.Children)
            .HasForeignKey(c => c.ParentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

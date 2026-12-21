using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Features.Drops.Entities;

internal sealed class DropConfiguration : IEntityTypeConfiguration<Drop>
{
    public void Configure(EntityTypeBuilder<Drop> builder)
    {
        builder.ToTable("drops");

        builder.HasKey(d => d.Id);

        builder.Property(d => d.Slug)
            .HasMaxLength(120)
            .IsRequired();

        builder.HasIndex(d => d.Slug)
            .IsUnique();

        builder.OwnsOne(d => d.Title, nb =>
        {
            nb.ToJson();
            nb.Property(t => t.En).HasJsonPropertyName("en").HasMaxLength(250);
            nb.Property(t => t.Uk).HasJsonPropertyName("uk").HasMaxLength(250);
        });
        builder.Navigation(d => d.Title).IsRequired();

        builder.OwnsOne(d => d.Description, nb =>
        {
            nb.ToJson();
            nb.Property(t => t.En).HasJsonPropertyName("en").HasMaxLength(4000);
            nb.Property(t => t.Uk).HasJsonPropertyName("uk").HasMaxLength(4000);
        });

        builder.Property(d => d.BannerImageUrl)
            .HasMaxLength(512);

        builder.Property(d => d.IsActive)
            .HasDefaultValue(true);

        builder.HasIndex(d => new { d.IsActive, d.ReleaseDateUtc });
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Features.Auth.Entities;

internal sealed class GuestSessionConfiguration : IEntityTypeConfiguration<GuestSession>
{
    public void Configure(EntityTypeBuilder<GuestSession> builder)
    {
        builder.ToTable("guest_sessions");

        builder.HasKey(gs => gs.Id);

        builder.Property(gs => gs.TokenHash)
            .HasMaxLength(128)
            .IsRequired();

        builder.HasIndex(gs => gs.TokenHash)
            .IsUnique();

        builder.Property(gs => gs.DeviceInfo)
            .HasMaxLength(256);

        builder.HasOne(gs => gs.MergedIntoUser)
            .WithMany()
            .HasForeignKey(gs => gs.MergedIntoUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

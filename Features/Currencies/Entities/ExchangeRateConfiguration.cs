using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Features.Currencies.Entities;

internal sealed class ExchangeRateConfiguration : IEntityTypeConfiguration<ExchangeRate>
{
    public void Configure(EntityTypeBuilder<ExchangeRate> builder)
    {
        builder.ToTable("exchange_rates", table =>
        {
            table.HasCheckConstraint("CK_exchange_rates_rate_positive", "\"RateToBase\" > 0");
        });

        builder.HasKey(er => er.Id);

        builder.Property(er => er.BaseCurrency)
            .HasMaxLength(3)
            .IsRequired();

        builder.Property(er => er.CurrencyCode)
            .HasMaxLength(3)
            .IsRequired();

        builder.Property(er => er.RateToBase)
            .HasPrecision(18, 6);

        builder.Property(er => er.Source)
            .HasMaxLength(32)
            .IsRequired();

        builder.HasIndex(er => new { er.BaseCurrency, er.CurrencyCode })
            .IsUnique();
    }
}

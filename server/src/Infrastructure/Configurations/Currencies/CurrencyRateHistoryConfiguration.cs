using Audex.Infrastructure.Entities.Currencies;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Audex.Infrastructure.Configurations.Currencies
{
    public class CurrencyRateHistoryConfiguration : IEntityTypeConfiguration<CurrencyRateHistory>
    {
        public void Configure(EntityTypeBuilder<CurrencyRateHistory> builder)
        {
            builder.Property(history => history.Rate)
                .HasPrecision(18, 6);

            builder.HasIndex(history => new { history.BaseCurrencyId, history.QuoteCurrencyId, history.Date })
                .IsUnique();

            builder.HasOne(history => history.BaseCurrency)
                .WithMany(currency => currency.BaseCurrencyRateHistories)
                .HasForeignKey(history => history.BaseCurrencyId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(history => history.QuoteCurrency)
                .WithMany()
                .HasForeignKey(history => history.QuoteCurrencyId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}

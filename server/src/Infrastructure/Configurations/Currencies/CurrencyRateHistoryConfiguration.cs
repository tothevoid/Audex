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

            builder.HasIndex(history => new { history.CurrencyId, history.Date })
                .IsUnique();

            builder.HasOne(history => history.Currency)
                .WithMany(currency => currency.CurrencyRateHistories)
                .HasForeignKey(history => history.CurrencyId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}

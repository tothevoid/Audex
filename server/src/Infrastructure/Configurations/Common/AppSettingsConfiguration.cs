using Audex.Infrastructure.Entities.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Audex.Infrastructure.Configurations.Common
{
    public class AppSettingsConfiguration : IEntityTypeConfiguration<AppSettings>
    {
        public void Configure(EntityTypeBuilder<AppSettings> builder)
        {
            builder.HasOne(settings => settings.CurrencySyncBaseCurrency)
                .WithMany()
                .HasForeignKey(settings => settings.CurrencySyncBaseCurrencyId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}

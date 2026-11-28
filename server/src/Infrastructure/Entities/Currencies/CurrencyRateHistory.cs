using System;
using Audex.Shared.Entities;

namespace Audex.Infrastructure.Entities.Currencies
{
    public class CurrencyRateHistory : BaseEntity
    {
        public Guid BaseCurrencyId { get; set; }

        public Currency BaseCurrency { get; set; } = null!;

        public Guid QuoteCurrencyId { get; set; }

        public Currency QuoteCurrency { get; set; } = null!;

        public DateOnly Date { get; set; }

        public decimal Rate { get; set; }

        public DateTime FetchedAt { get; set; } = DateTime.UtcNow;
    }
}

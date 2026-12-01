using System;
using Audex.Shared.Entities;

namespace Audex.Infrastructure.Entities.Currencies
{
    public class CurrencyRateHistory : BaseEntity
    {
        public Guid CurrencyId { get; set; }

        public Currency Currency { get; set; } = null!;

        public DateOnly Date { get; set; }

        public decimal Rate { get; set; }

        public DateTime FetchedAt { get; set; } = DateTime.UtcNow;
    }
}

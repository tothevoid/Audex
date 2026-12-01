using System;

namespace Audex.Application.DTO.Currencies
{
    public class CurrencyRateHistoryDto
    {
        public Guid CurrencyId { get; set; }

        public DateOnly Date { get; set; }

        public decimal Rate { get; set; }
    }
}

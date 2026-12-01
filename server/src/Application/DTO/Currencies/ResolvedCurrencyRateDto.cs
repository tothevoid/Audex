#nullable enable
using System;

namespace Audex.Application.DTO.Currencies
{
    public class ResolvedCurrencyRateDto
    {
        public DateOnly RequestedDate { get; set; }

        public DateOnly? EffectiveDate { get; set; }

        public decimal Rate { get; set; }

        public static ResolvedCurrencyRateDto Create(
            DateOnly requestedDate,
            DateOnly? effectiveDate,
            decimal rate)
        {
            return new ResolvedCurrencyRateDto
            {
                RequestedDate = requestedDate,
                EffectiveDate = effectiveDate,
                Rate = rate
            };
        }
    }
}

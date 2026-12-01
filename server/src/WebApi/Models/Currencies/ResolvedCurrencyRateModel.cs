using System;

namespace Audex.WebApi.Models.Currencies
{
    public class ResolvedCurrencyRateModel
    {
        public DateOnly RequestedDate { get; set; }

        public DateOnly? EffectiveDate { get; set; }

        public decimal Rate { get; set; }
    }
}

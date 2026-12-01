using System;

namespace Audex.WebApi.Models.Currencies
{
    public class CurrencyHistoryBackfillRequestModel
    {
        public Guid CurrencyId { get; set; }

        public DateOnly FromDate { get; set; }

        public DateOnly ToDate { get; set; }
    }
}

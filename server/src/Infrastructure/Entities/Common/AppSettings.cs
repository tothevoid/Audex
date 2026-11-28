#nullable enable
using System;
using Audex.Infrastructure.Entities.Currencies;
using Audex.Shared.Entities;

namespace Audex.Infrastructure.Entities.Common
{
    public class AppSettings : BaseEntity
    {
        public Guid? CurrencySyncBaseCurrencyId { get; set; }

        public Currency? CurrencySyncBaseCurrency { get; set; }
    }
}

#nullable enable
using System;
using Audex.Shared.Entities;
using Audex.WebApi.Models.Currencies;

namespace Audex.WebApi.Models.Common
{
    public class AppSettingsModel : BaseEntity
    {
        public Guid? CurrencySyncBaseCurrencyId { get; set; }

        public CurrencyModel? CurrencySyncBaseCurrency { get; set; }
    }
}

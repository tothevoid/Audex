#nullable enable
using System;
using Audex.Application.DTO.Currencies;
using Audex.Shared.Entities;

namespace Audex.Application.DTO.Common
{
    public class AppSettingsDto : BaseEntity
    {
        public Guid? CurrencySyncBaseCurrencyId { get; set; }

        public CurrencyDto? CurrencySyncBaseCurrency { get; set; }
    }
}

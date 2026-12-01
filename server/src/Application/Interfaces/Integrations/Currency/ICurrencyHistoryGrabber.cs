#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Audex.Application.DTO.Common;

namespace Audex.Application.Interfaces.Integrations.Currency
{
    public interface ICurrencyHistoryGrabber
    {
        Task<IReadOnlyList<DateValueDto>> FetchHistoricalRatesAsync(
            string currencyCode,
            DateOnly fromDate,
            DateOnly toDate,
            CancellationToken cancellationToken = default);
    }
}

#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Audex.Application.DTO.Common;
using Audex.Application.DTO.Currencies;

namespace Audex.Application.Interfaces.Currencies
{
    public interface ICurrencyHistoryService
    {
        Task<IReadOnlyList<CurrencyRateHistoryDto>> GetRecordsAsync(
            IEnumerable<Guid> currencyIds,
            DateOnly fromDate,
            DateOnly toDate,
            CancellationToken cancellationToken = default);

        Task<int> UpsertRatesAsync(
            Guid currencyId,
            IEnumerable<DateValueDto> rates,
            CancellationToken cancellationToken = default);

        Task ClearAllAsync(CancellationToken cancellationToken = default);

        Task<(DateOnly? MinDate, DateOnly? MaxDate)> GetDateBoundsAsync(
            Guid currencyId,
            CancellationToken cancellationToken = default);
    }
}

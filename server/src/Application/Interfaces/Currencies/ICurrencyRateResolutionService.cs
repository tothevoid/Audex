#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Audex.Application.DTO.Common;
using Audex.Application.DTO.Currencies;

namespace Audex.Application.Interfaces.Currencies
{
    public interface ICurrencyRateResolutionService
    {
        Task<IReadOnlyList<DateValueDto>> GetCurrencyHistoryAsync(
            Guid currencyId,
            DateOnly fromDate,
            DateOnly toDate,
            Guid? relativeToCurrencyId = null,
            CancellationToken cancellationToken = default);

        Task<ResolvedCurrencyRateDto> GetRateOnDateAsync(
            Guid currencyId,
            DateOnly date,
            Guid? relativeToCurrencyId = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyDictionary<(Guid CurrencyId, DateOnly Date), decimal>> GetCurrenciesHistoriesAsync(
            IEnumerable<Guid> currencyIds,
            IEnumerable<DateOnly> dates,
            Guid? relativeToCurrencyId = null,
            CancellationToken cancellationToken = default);
    }
}

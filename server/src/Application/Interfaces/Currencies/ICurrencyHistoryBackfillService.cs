#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Audex.Application.Interfaces.Currencies
{
    public interface ICurrencyHistoryBackfillService
    {
        Task<int> EnsureRecentHistoryFilledAsync(CancellationToken cancellationToken = default);

        Task<int> LoadHistoryInRangeAsync(
            Guid currencyId,
            DateOnly fromDate,
            DateOnly toDate,
            CancellationToken cancellationToken = default);
    }
}

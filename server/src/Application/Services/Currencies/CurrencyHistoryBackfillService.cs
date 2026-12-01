#nullable enable
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Audex.Application.Constants;
using Audex.Application.Interfaces.Common;
using Audex.Application.Interfaces.Currencies;
using Audex.Application.Interfaces.Integrations.Currency;
using Audex.Application.Interfaces.Localization;
using Audex.Application.Interfaces.Transactions;

namespace Audex.Application.Services.Currencies
{
    public class CurrencyHistoryBackfillService : ICurrencyHistoryBackfillService
    {
        private const int DefaultLookbackYears = 1;
        private const int HolidayBufferDays = 7;

        private readonly ICurrencyService _currencyService;
        private readonly ICurrencyHistoryService _currencyHistoryService;
        private readonly ICurrencyHistoryGrabber _currencyHistoryGrabber;
        private readonly ITransactionsService _transactionsService;
        private readonly IAppSettingsService _appSettingsService;
        private readonly ILocalizationService _localizer;

        public CurrencyHistoryBackfillService(
            ICurrencyService currencyService,
            ICurrencyHistoryService currencyHistoryService,
            ICurrencyHistoryGrabber currencyHistoryGrabber,
            ITransactionsService transactionsService,
            IAppSettingsService appSettingsService,
            ILocalizationService localizer)
        {
            _currencyService = currencyService;
            _currencyHistoryService = currencyHistoryService;
            _currencyHistoryGrabber = currencyHistoryGrabber;
            _transactionsService = transactionsService;
            _appSettingsService = appSettingsService;
            _localizer = localizer;
        }

        public async Task<int> EnsureRecentHistoryFilledAsync(CancellationToken cancellationToken = default)
        {
            var syncBaseCurrencyId = await ResolveSyncBaseCurrencyIdAsync();
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var earliestTransactionDate = await _transactionsService.GetEarliestDateAsync();
            var requiredStartDate = earliestTransactionDate.HasValue
                ? earliestTransactionDate.Value.AddDays(-HolidayBufferDays)
                : today.AddYears(-DefaultLookbackYears);

            var currencies = (await _currencyService.GetAllAsync())
                .Where(currency => currency.Id != syncBaseCurrencyId)
                .ToList();

            var totalUpserted = 0;
            foreach (var currency in currencies)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var (minExistingDate, maxExistingDate) = await _currencyHistoryService.GetDateBoundsAsync(
                    currency.Id,
                    cancellationToken);

                if (!minExistingDate.HasValue || !maxExistingDate.HasValue)
                {
                    totalUpserted += await FetchAndUpsertRangeAsync(
                        currency.Id,
                        currency.Name,
                        requiredStartDate,
                        today,
                        cancellationToken);
                    continue;
                }

                if (requiredStartDate < minExistingDate.Value)
                {
                    totalUpserted += await FetchAndUpsertRangeAsync(
                        currency.Id,
                        currency.Name,
                        requiredStartDate,
                        minExistingDate.Value.AddDays(-1),
                        cancellationToken);
                }

                if (maxExistingDate.Value < today.AddDays(-1))
                {
                    totalUpserted += await FetchAndUpsertRangeAsync(
                        currency.Id,
                        currency.Name,
                        maxExistingDate.Value.AddDays(1),
                        today,
                        cancellationToken);
                }
            }

            return totalUpserted;
        }

        public async Task<int> LoadHistoryInRangeAsync(
            Guid currencyId,
            DateOnly fromDate,
            DateOnly toDate,
            CancellationToken cancellationToken = default)
        {
            var syncBaseCurrencyId = await ResolveSyncBaseCurrencyIdAsync();
            if (currencyId == Guid.Empty || currencyId == syncBaseCurrencyId || fromDate > toDate)
            {
                return 0;
            }

            var currency = await _currencyService.GetByIdAsync(currencyId);
            if (currency == null)
            {
                return 0;
            }

            return await FetchAndUpsertRangeAsync(
                currency.Id,
                currency.Name,
                fromDate,
                toDate,
                cancellationToken);
        }

        private async Task<Guid> ResolveSyncBaseCurrencyIdAsync()
        {
            var settings = await _appSettingsService.GetAsync();
            if (!settings.CurrencySyncBaseCurrencyId.HasValue || settings.CurrencySyncBaseCurrencyId.Value == Guid.Empty)
            {
                throw new InvalidOperationException(_localizer.Get(LocalizationKeys.Currencies.CurrencySyncBaseNotConfigured));
            }

            return settings.CurrencySyncBaseCurrencyId.Value;
        }

        private async Task<int> FetchAndUpsertRangeAsync(
            Guid currencyId,
            string currencyCode,
            DateOnly fromDate,
            DateOnly toDate,
            CancellationToken cancellationToken)
        {
            if (fromDate > toDate)
            {
                return 0;
            }

            var fetchedRates = await _currencyHistoryGrabber.FetchHistoricalRatesAsync(
                currencyCode,
                fromDate,
                toDate,
                cancellationToken);

            if (fetchedRates.Count == 0)
            {
                return 0;
            }

            return await _currencyHistoryService.UpsertRatesAsync(
                currencyId,
                fetchedRates,
                cancellationToken);
        }
    }
}

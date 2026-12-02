#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Audex.Application.DTO.Common;
using Audex.Application.DTO.Currencies;
using Audex.Application.Interfaces.Common;
using Audex.Application.Interfaces.Currencies;
using Audex.Application.Interfaces.User;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Audex.Application.Services.Currencies
{
    public class CurrencyRateResolutionService : ICurrencyRateResolutionService
    {
        private readonly ICurrencyHistoryService _currencyHistoryService;
        private readonly ICurrencyService _currencyService;
        private readonly IUserProfileService _userProfileService;
        private readonly IAppSettingsService _appSettingsService;
        private readonly ILogger<CurrencyRateResolutionService> _logger;

        public CurrencyRateResolutionService(
            ICurrencyHistoryService currencyHistoryService,
            ICurrencyService currencyService,
            IUserProfileService userProfileService,
            IAppSettingsService appSettingsService,
            ILogger<CurrencyRateResolutionService>? logger = null)
        {
            _currencyHistoryService = currencyHistoryService;
            _currencyService = currencyService;
            _userProfileService = userProfileService;
            _appSettingsService = appSettingsService;
            _logger = logger ?? NullLogger<CurrencyRateResolutionService>.Instance;
        }

        public async Task<IReadOnlyList<DateValueDto>> GetCurrencyHistoryAsync(
            Guid currencyId,
            DateOnly fromDate,
            DateOnly toDate,
            Guid? relativeToCurrencyId = null,
            CancellationToken cancellationToken = default)
        {
            if (currencyId == Guid.Empty)
            {
                return Array.Empty<DateValueDto>();
            }

            var effectiveRelativeCurrencyId = await ResolveRelativeCurrencyIdAsync(relativeToCurrencyId);
            if (currencyId == effectiveRelativeCurrencyId)
            {
                return Array.Empty<DateValueDto>();
            }

            var rates = await LoadResolvedRatesAsync([currencyId], effectiveRelativeCurrencyId, fromDate, toDate, cancellationToken);

            return rates
                .OrderBy(pair => pair.Key.Date)
                .Select(pair => new DateValueDto { Date = pair.Key.Date, Value = pair.Value })
                .ToList();
        }

        public async Task<ResolvedCurrencyRateDto> GetRateOnDateAsync(
            Guid currencyId,
            DateOnly date,
            Guid? relativeToCurrencyId = null,
            CancellationToken cancellationToken = default)
        {
            if (currencyId == Guid.Empty)
            {
                throw new ArgumentException("Currency ID cannot be empty.", nameof(currencyId));
            }

            var effectiveRelativeCurrencyId = await ResolveRelativeCurrencyIdAsync(relativeToCurrencyId);
            if (currencyId == effectiveRelativeCurrencyId)
            {
                return ResolvedCurrencyRateDto.Create(date, date, 1m);
            }

            var rates = await LoadResolvedRatesAsync([currencyId], effectiveRelativeCurrencyId, date, date, cancellationToken);
            if (rates.TryGetValue((currencyId, date), out var historicalRate))
            {
                return ResolvedCurrencyRateDto.Create(date, date, historicalRate);
            }

            var baseCurrency = await _currencyService.GetByIdAsync(currencyId)
                ?? throw new KeyNotFoundException($"Currency '{currencyId}' was not found.");

            return ResolvedCurrencyRateDto.Create(date, null, baseCurrency.Rate);
        }

        public async Task<IReadOnlyDictionary<(Guid CurrencyId, DateOnly Date), decimal>> GetCurrenciesHistoriesAsync(
            IEnumerable<Guid> currencyIds,
            IEnumerable<DateOnly> dates,
            Guid? relativeToCurrencyId = null,
            CancellationToken cancellationToken = default)
        {
            var distinctCurrencyIds = currencyIds.Where(id => id != Guid.Empty).Distinct().ToList();
            var distinctDates = dates.Distinct().ToList();

            if (distinctCurrencyIds.Count == 0 || distinctDates.Count == 0)
            {
                return new Dictionary<(Guid CurrencyId, DateOnly Date), decimal>();
            }

            var effectiveRelativeCurrencyId = await ResolveRelativeCurrencyIdAsync(relativeToCurrencyId);
            var historicalRates = await LoadResolvedRatesAsync(
                distinctCurrencyIds,
                effectiveRelativeCurrencyId,
                distinctDates.Min(),
                distinctDates.Max(),
                cancellationToken);

            var result = new Dictionary<(Guid CurrencyId, DateOnly Date), decimal>();

            foreach (var currencyId in distinctCurrencyIds)
            {
                foreach (var date in distinctDates)
                {
                    if (currencyId == effectiveRelativeCurrencyId)
                    {
                        result[(currencyId, date)] = 1m;
                        continue;
                    }

                    if (historicalRates.TryGetValue((currencyId, date), out var historicalRate))
                    {
                        result[(currencyId, date)] = historicalRate;
                        continue;
                    }

                    _logger.LogWarning(
                        "Missing historical exchange rate for currency {CurrencyId} relative to {RelativeToCurrencyId} on {Date}.",
                        currencyId,
                        effectiveRelativeCurrencyId,
                        date);
                }
            }

            return result;
        }

        private async Task<IReadOnlyDictionary<(Guid CurrencyId, DateOnly Date), decimal>> LoadResolvedRatesAsync(
            IEnumerable<Guid> currencyIds,
            Guid relativeToCurrencyId,
            DateOnly fromDate,
            DateOnly toDate,
            CancellationToken cancellationToken)
        {
            var resolvedRates = new Dictionary<(Guid CurrencyId, DateOnly Date), decimal>();
            var requestedCurrencyIds = currencyIds
                .Where(id => id != relativeToCurrencyId)
                .ToHashSet();

            if (requestedCurrencyIds.Count == 0)
            {
                return resolvedRates;
            }

            var settings = await _appSettingsService.GetAsync();
            var syncBaseCurrencyId = settings.CurrencySyncBaseCurrencyId;

            if (!syncBaseCurrencyId.HasValue)
            {
                return resolvedRates;
            }

            var targetCurrencyIds = new HashSet<Guid>(requestedCurrencyIds);
            if (relativeToCurrencyId != syncBaseCurrencyId.Value)
            {
                targetCurrencyIds.Add(relativeToCurrencyId);
            }

            var records = await _currencyHistoryService.GetRecordsAsync(
                targetCurrencyIds,
                fromDate,
                toDate,
                cancellationToken);

            if (records.Count == 0)
            {
                return resolvedRates;
            }

            var rawRates = records.ToDictionary(
                history => (history.CurrencyId, history.Date),
                history => history.Rate);

            if (relativeToCurrencyId == syncBaseCurrencyId.Value)
            {
                return rawRates;
            }

            return BuildCrossRates(records, rawRates, requestedCurrencyIds, relativeToCurrencyId, syncBaseCurrencyId.Value);
        }

        private static Dictionary<(Guid CurrencyId, DateOnly Date), decimal> BuildCrossRates(
            IReadOnlyList<CurrencyRateHistoryDto> records,
            IReadOnlyDictionary<(Guid CurrencyId, DateOnly Date), decimal> rawRates,
            IReadOnlySet<Guid> requestedCurrencyIds,
            Guid relativeToCurrencyId,
            Guid syncBaseCurrencyId)
        {
            var resolvedRates = new Dictionary<(Guid CurrencyId, DateOnly Date), decimal>();
            var relativeRecords = records
                .Where(history => history.CurrencyId == relativeToCurrencyId && history.Rate > 0);

            foreach (var relativeRecord in relativeRecords)
            {
                foreach (var currencyId in requestedCurrencyIds)
                {
                    if (currencyId == syncBaseCurrencyId)
                    {
                        resolvedRates[(currencyId, relativeRecord.Date)] = Math.Round(1m / relativeRecord.Rate, 6, MidpointRounding.AwayFromZero);
                        continue;
                    }

                    if (rawRates.TryGetValue((currencyId, relativeRecord.Date), out var currencyRate))
                    {
                        resolvedRates[(currencyId, relativeRecord.Date)] = Math.Round(currencyRate / relativeRecord.Rate, 6, MidpointRounding.AwayFromZero);
                    }
                }
            }

            return resolvedRates;
        }

        private async Task<Guid> ResolveRelativeCurrencyIdAsync(Guid? relativeToCurrencyId)
        {
            if (relativeToCurrencyId.HasValue && relativeToCurrencyId.Value != Guid.Empty)
            {
                return relativeToCurrencyId.Value;
            }

            var profile = await _userProfileService.GetAsync();
            if (profile?.Currency != null && profile.Currency.Id != Guid.Empty)
            {
                return profile.Currency.Id;
            }

            throw new InvalidOperationException("Unable to resolve relative currency. No user profile or relative currency ID provided.");
        }
    }
}

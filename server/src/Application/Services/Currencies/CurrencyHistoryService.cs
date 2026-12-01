#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Audex.Application.DTO.Common;
using Audex.Application.DTO.Currencies;
using Audex.Application.Interfaces.Currencies;
using Audex.Application.Mappings;
using Audex.Infrastructure.Entities.Currencies;
using Audex.Infrastructure.Interfaces.Database;

namespace Audex.Application.Services.Currencies
{
    public class CurrencyHistoryService : ICurrencyHistoryService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IRepository<CurrencyRateHistory> _historyRepository;
        private readonly ApplicationMapper _mapper;

        public CurrencyHistoryService(
            IUnitOfWork unitOfWork,
            ApplicationMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _historyRepository = unitOfWork.CreateRepository<CurrencyRateHistory>();
            _mapper = mapper;
        }

        public async Task<IReadOnlyList<CurrencyRateHistoryDto>> GetRecordsAsync(
            IEnumerable<Guid> currencyIds,
            DateOnly fromDate,
            DateOnly toDate,
            CancellationToken cancellationToken = default)
        {
            var currencyIdSet = currencyIds.Where(id => id != Guid.Empty).ToHashSet();

            if (currencyIdSet.Count == 0 || fromDate > toDate)
            {
                return Array.Empty<CurrencyRateHistoryDto>();
            }

            var records = await _historyRepository.GetAllAsync(
                history => currencyIdSet.Contains(history.CurrencyId)
                    && history.Date >= fromDate
                    && history.Date <= toDate,
                disableTracking: true);

            return _mapper.Map(records).ToList();
        }

        public async Task<int> UpsertRatesAsync(
            Guid currencyId,
            IEnumerable<DateValueDto> rates,
            CancellationToken cancellationToken = default)
        {
            var ratesByDate = rates
                .Where(rate => rate.Value > 0)
                .GroupBy(rate => rate.Date)
                .ToDictionary(group => group.Key, group => group.Last().Value);

            if (ratesByDate.Count == 0)
            {
                return 0;
            }

            var minDate = ratesByDate.Keys.Min();
            var maxDate = ratesByDate.Keys.Max();
            var filledRates = FillNonWorkingDays(minDate, maxDate, ratesByDate);

            var existingRecords = (await _historyRepository.GetAllAsync(
                history => history.CurrencyId == currencyId
                    && history.Date >= minDate
                    && history.Date <= maxDate,
                disableTracking: false))
                .ToDictionary(history => history.Date);

            var affectedCount = 0;
            var fetchedAt = DateTime.UtcNow;

            foreach (var ratePoint in filledRates)
            {
                if (existingRecords.TryGetValue(ratePoint.Date, out var existing))
                {
                    if (existing.Rate != ratePoint.Value)
                    {
                        existing.Rate = ratePoint.Value;
                        existing.FetchedAt = fetchedAt;
                        _historyRepository.Update(existing);
                        affectedCount++;
                    }
                }
                else
                {
                    await _historyRepository.AddAsync(new CurrencyRateHistory
                    {
                        Id = Guid.NewGuid(),
                        CurrencyId = currencyId,
                        Date = ratePoint.Date,
                        Rate = ratePoint.Value,
                        FetchedAt = fetchedAt
                    });
                    affectedCount++;
                }
            }

            if (affectedCount > 0)
            {
                await _unitOfWork.CommitAsync();
            }

            return affectedCount;
        }

        public async Task ClearAllAsync(CancellationToken cancellationToken = default)
        {
            await _historyRepository.DeleteAllAsync();
        }

        public async Task<(DateOnly? MinDate, DateOnly? MaxDate)> GetDateBoundsAsync(
            Guid currencyId,
            CancellationToken cancellationToken = default)
        {
            var earliest = await _historyRepository.GetMinAsync(
                history => history.Date,
                history => history.CurrencyId == currencyId);

            var latest = await _historyRepository.GetMaxAsync(
                history => history.Date,
                history => history.CurrencyId == currencyId);

            return (earliest?.Date, latest?.Date);
        }

        private static List<DateValueDto> FillNonWorkingDays(
            DateOnly minDate,
            DateOnly maxDate,
            IReadOnlyDictionary<DateOnly, decimal> ratesByDate)
        {
            var expanded = new List<DateValueDto>();
            decimal lastKnownRate = 0m;

            for (var currentDate = minDate; currentDate <= maxDate; currentDate = currentDate.AddDays(1))
            {
                if (ratesByDate.TryGetValue(currentDate, out var rate) && rate > 0)
                {
                    lastKnownRate = rate;
                }

                if (lastKnownRate > 0)
                {
                    expanded.Add(new DateValueDto
                    {
                        Date = currentDate,
                        Value = lastKnownRate
                    });
                }
            }

            return expanded;
        }
    }
}

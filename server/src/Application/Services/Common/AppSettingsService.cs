#nullable enable
using System;
using System.Linq;
using System.Threading.Tasks;
using Audex.Application.DTO.Common;
using Audex.Application.Interfaces.Common;
using Audex.Application.Interfaces.Currencies;
using Audex.Application.Mappings;
using Audex.Infrastructure.Constants;
using Audex.Infrastructure.Entities.Common;
using Audex.Infrastructure.Interfaces.Database;
using Microsoft.EntityFrameworkCore;

namespace Audex.Application.Services.Common
{
    public class AppSettingsService : IAppSettingsService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IRepository<AppSettings> _appSettingsRepository;
        private readonly ICurrencyHistoryService _currencyHistoryService;
        private readonly ApplicationMapper _mapper;

        public AppSettingsService(
            IUnitOfWork unitOfWork,
            ICurrencyHistoryService currencyHistoryService,
            ApplicationMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _currencyHistoryService = currencyHistoryService;
            _mapper = mapper;
            _appSettingsRepository = unitOfWork.CreateRepository<AppSettings>();
        }

        public async Task<AppSettingsDto> GetAsync()
        {
            var settings = await _appSettingsRepository.GetByIdAsync(
                AppSettingsConstants.DefaultAppSettingsId,
                GetFullHierarchyColumns,
                disableTracking: true);

            return _mapper.Map(settings!);
        }

        public async Task<OperationResultDto<bool>> UpdateAsync(AppSettingsDto settingsDto)
        {
            var existing = await _appSettingsRepository.GetByIdAsync(
                AppSettingsConstants.DefaultAppSettingsId,
                disableTracking: false);

            var targetCurrencyId = settingsDto.CurrencySyncBaseCurrencyId.HasValue && settingsDto.CurrencySyncBaseCurrencyId.Value != Guid.Empty
                ? settingsDto.CurrencySyncBaseCurrencyId
                : settingsDto.CurrencySyncBaseCurrency?.Id;

            var baseCurrencyChanged = existing.CurrencySyncBaseCurrencyId != targetCurrencyId;

            existing.CurrencySyncBaseCurrencyId = targetCurrencyId;
            _appSettingsRepository.Update(existing);

            // TODO: Wrap updating settings and clearing currency rate history in a single database transaction.
            await _unitOfWork.CommitAsync();

            if (baseCurrencyChanged)
            {
                await _currencyHistoryService.ClearAllAsync();
            }

            return OperationResultDto<bool>.Success(true);
        }

        private static IQueryable<AppSettings> GetFullHierarchyColumns(IQueryable<AppSettings> query)
        {
            return query.Include(settings => settings.CurrencySyncBaseCurrency);
        }
    }
}

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Audex.Application.Attributes.Scheduler;
using Audex.Application.Constants;
using Audex.Application.DTO.Common;
using Audex.Application.DTO.Currencies;
using Audex.Application.DTO.Scheduler;
using Audex.Application.Enums.Scheduler;
using Audex.Application.Interfaces.Common;
using Audex.Application.Interfaces.Currencies;
using Audex.Application.Interfaces.DatabaseBackup;
using Audex.Application.Interfaces.Localization;
using Audex.Application.Interfaces.Notifications;
using Audex.Application.Interfaces.Scheduler;
using Audex.Application.Interfaces.User;
using Audex.Infrastructure.Constants;
using Audex.Infrastructure.Entities.Notifications;
using Audex.Infrastructure.Interfaces.Messages;
using Audex.Shared.Constants;
using TickerQ.Utilities.Base;

namespace Audex.Application.Jobs
{
    [ScheduledJob(
        taskName: "SyncCurrencyRates",
        displayNameKey: LocalizationKeys.Jobs.SyncCurrencyRates.Name,
        descriptionKey: LocalizationKeys.Jobs.SyncCurrencyRates.Description,
        categoryKey: LocalizationKeys.Jobs.Categories.Currencies,
        defaultCronExpression: "0 0 * * * *",
        allowStartupCatchUp: true)]
    public class SyncCurrencyRatesJob : ScheduledJobBase
    {
        private readonly ICurrencyService _currencyService;
        private readonly ICurrencyHistoryBackfillService _backfillService;
        private readonly IAppSettingsService _appSettingsService;
        private readonly IUserProfileService _userProfileService;
        private readonly IServerNotifier _serverNotifier;
        private readonly INotificationService _notificationService;
        private readonly ILocalizationService _localizer;

        public SyncCurrencyRatesJob(
            ICurrencyService currencyService,
            ICurrencyHistoryBackfillService backfillService,
            IAppSettingsService appSettingsService,
            IUserProfileService userProfileService,
            ILocalizationService localizer,
            IDatabaseStateService databaseStateService,
            ISchedulerAttachmentService attachmentService,
            IServerNotifier serverNotifier,
            INotificationService notificationService)
            : base(databaseStateService, attachmentService, serverNotifier, userProfileService)
        {
            _currencyService = currencyService;
            _backfillService = backfillService;
            _appSettingsService = appSettingsService;
            _userProfileService = userProfileService;
            _serverNotifier = serverNotifier;
            _notificationService = notificationService;
            _localizer = localizer;
        }

        [TickerFunction(functionName: "SyncCurrencyRates")]
        public async Task SyncCurrencyRatesAsync(
            TickerFunctionContext context,
            CancellationToken cancellationToken = default)
        {
            await ExecuteAsync(
                triggerSource: ScheduledTaskTriggerSource.Scheduled,
                cancellationToken: cancellationToken,
                occurrenceId: context.Id);
        }

        protected override async Task<JobExecutionResult> ExecuteCoreAsync(
            ScheduledTaskTriggerSource triggerSource,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var appSettings = await _appSettingsService.GetAsync();
            if (!appSettings.CurrencySyncBaseCurrencyId.HasValue || appSettings.CurrencySyncBaseCurrency == null)
            {
                throw new InvalidOperationException(
                    _localizer.Get(LocalizationKeys.Scheduler.SyncCurrencyRatesMissingBaseCurrency));
            }

            var userProfile = await _userProfileService.GetAsync();
            var mainCurrency = userProfile?.Currency;
            if (mainCurrency == null)
            {
                var allCurrencies = (await _currencyService.GetAllAsync()).ToList();
                mainCurrency = allCurrencies.FirstOrDefault(currency => currency.Id == appSettings.CurrencySyncBaseCurrencyId.Value)
                    ?? allCurrencies.FirstOrDefault();
            }

            if (mainCurrency == null)
            {
                throw new InvalidOperationException("Main currency for rate synchronization was not found.");
            }

            cancellationToken.ThrowIfCancellationRequested();
            var updatedCount = await _currencyService.SyncRatesAsync(mainCurrency, cancellationToken);

            var utcNow = DateTime.UtcNow;
            await _backfillService.EnsureRecentHistoryFilledAsync(cancellationToken);

            await _serverNotifier.SendToAllAsync(
                ServerNotificationEvents.CurrencyRatesUpdated,
                new CurrencyRatesUpdatedDto { Date = utcNow });

            await _notificationService.CreateAsync(
                title: _localizer.Get(LocalizationKeys.Notifications.CurrencyRatesSyncedTitle),
                message: _localizer.Get(LocalizationKeys.Notifications.CurrencyRatesSyncedMessage, utcNow.ToString("HH:mm")),
                severity: NotificationSeverity.Info,
                category: "Currencies");

            var logMessage = _localizer.Get(
                LocalizationKeys.Scheduler.SyncCurrencyRatesSuccess,
                updatedCount);

            return JobExecutionResult.Success(logMessage);
        }
    }
}


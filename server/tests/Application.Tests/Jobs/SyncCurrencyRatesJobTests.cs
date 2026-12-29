using System;
using System.Threading.Tasks;
using Audex.Application.DTO.Common;
using Audex.Application.DTO.Currencies;
using Audex.Application.Enums.Scheduler;
using Audex.Application.Interfaces.Common;
using Audex.Application.Jobs;
using Audex.Infrastructure.Constants;
using Audex.Infrastructure.Interfaces.Messages;
using Audex.Shared.Constants;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace Audex.Application.Tests.Jobs
{
    public class SyncCurrencyRatesJobTests : TestBase
    {
        public SyncCurrencyRatesJobTests(ServiceProviderFixture serviceProviderFixture) : base(serviceProviderFixture)
        {
        }

        [Fact]
        public async Task TestSyncCurrencyRates_ThrowsReadableError_WhenBaseCurrencyNotConfigured()
        {
            await ExecuteScopeAsync(async serviceProvider =>
            {
                var appSettingsService = serviceProvider.GetRequiredService<IAppSettingsService>();
                await appSettingsService.UpdateAsync(new AppSettingsDto
                {
                    Id = AppSettingsConstants.DefaultAppSettingsId,
                    CurrencySyncBaseCurrencyId = null
                });

                var job = serviceProvider.GetRequiredService<SyncCurrencyRatesJob>();

                var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    job.ExecuteAsync(triggerSource: ScheduledTaskTriggerSource.Manual));

                Assert.False(string.IsNullOrWhiteSpace(exception.Message));
            });
        }

        [Fact]
        public async Task TestSyncCurrencyRates_ExecutesSuccessfully_WhenBaseCurrencyConfigured()
        {
            await ExecuteScopeAsync(async serviceProvider =>
            {
                var appSettingsService = serviceProvider.GetRequiredService<IAppSettingsService>();
                await appSettingsService.UpdateAsync(new AppSettingsDto
                {
                    Id = AppSettingsConstants.DefaultAppSettingsId,
                    CurrencySyncBaseCurrencyId = CurrencyConstants.RUB
                });

                var serverNotifier = new Mock<IServerNotifier>();
                var job = ActivatorUtilities.CreateInstance<SyncCurrencyRatesJob>(serviceProvider, serverNotifier.Object);
                var startedAt = DateTime.UtcNow;

                await job.ExecuteAsync(triggerSource: ScheduledTaskTriggerSource.Manual);

                var finishedAt = DateTime.UtcNow;
                serverNotifier.Verify(notifier => notifier.SendToGroupAsync(
                    ServerNotificationGroups.CurrencyRates,
                    ServerNotificationEvents.CurrencyRatesUpdated,
                    It.Is<CurrencyRatesUpdatedDto>(payload =>
                        payload.Date.Kind == DateTimeKind.Utc &&
                        payload.Date >= startedAt && payload.Date <= finishedAt)), Times.Once);
                serverNotifier.Verify(notifier => notifier.SendToGroupAsync(
                    ServerNotificationGroups.Scheduler,
                    ServerNotificationEvents.ScheduledTaskStarted,
                    "SyncCurrencyRates"), Times.Once);
                serverNotifier.VerifyNoOtherCalls();
            });
        }
    }
}

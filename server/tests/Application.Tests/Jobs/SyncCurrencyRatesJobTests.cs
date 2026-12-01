using System;
using System.Threading.Tasks;
using Audex.Application.DTO.Common;
using Audex.Application.Enums.Scheduler;
using Audex.Application.Interfaces.Common;
using Audex.Application.Jobs;
using Audex.Infrastructure.Constants;
using Microsoft.Extensions.DependencyInjection;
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

                var job = serviceProvider.GetRequiredService<SyncCurrencyRatesJob>();

                await job.ExecuteAsync(triggerSource: ScheduledTaskTriggerSource.Manual);
            });
        }
    }
}

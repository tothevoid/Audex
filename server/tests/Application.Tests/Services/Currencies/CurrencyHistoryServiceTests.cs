using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Audex.Application.DTO.Common;
using Audex.Application.Interfaces.Common;
using Audex.Application.Interfaces.Currencies;
using Audex.Infrastructure.Constants;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Audex.Application.Tests.Services.Currencies
{
    public class CurrencyHistoryServiceTests : TestBase
    {
        public CurrencyHistoryServiceTests(ServiceProviderFixture serviceProviderFixture) : base(serviceProviderFixture)
        {
        }

        [Fact]
        public async Task UpsertAndGetRateOnDateAsync_ResolvesExactAndWeekendFallback()
        {
            await ExecuteScopeAsync(async serviceProvider =>
            {
                var appSettingsService = serviceProvider.GetRequiredService<IAppSettingsService>();
                await appSettingsService.UpdateAsync(new AppSettingsDto
                {
                    Id = AppSettingsConstants.DefaultAppSettingsId,
                    CurrencySyncBaseCurrencyId = CurrencyConstants.RUB
                });

                var historyService = serviceProvider.GetRequiredService<ICurrencyHistoryService>();
                var resolutionService = serviceProvider.GetRequiredService<ICurrencyRateResolutionService>();

                var upserted = await historyService.UpsertRatesAsync(
                    CurrencyConstants.USD,
                    [
                        new DateValueDto { Date = new DateOnly(2024, 10, 11), Value = 96.5m },
                        new DateValueDto { Date = new DateOnly(2024, 10, 14), Value = 97.2m }
                    ]);

                Assert.Equal(4, upserted);

                // Exact date
                var fridayRate = await resolutionService.GetRateOnDateAsync(CurrencyConstants.USD, new DateOnly(2024, 10, 11), CurrencyConstants.RUB);
                Assert.Equal(96.5m, fridayRate.Rate);
                Assert.Equal(new DateOnly(2024, 10, 11), fridayRate.EffectiveDate);

                // Weekend is explicitly populated with previous rate -> exact date 2024-10-13
                var sundayRate = await resolutionService.GetRateOnDateAsync(CurrencyConstants.USD, new DateOnly(2024, 10, 13), CurrencyConstants.RUB);
                Assert.Equal(96.5m, sundayRate.Rate);
                Assert.Equal(new DateOnly(2024, 10, 13), sundayRate.EffectiveDate);

                // Same currency -> 1
                var rubRate = await resolutionService.GetRateOnDateAsync(CurrencyConstants.RUB, new DateOnly(2024, 10, 13), CurrencyConstants.RUB);
                Assert.Equal(1m, rubRate.Rate);
                Assert.Equal(new DateOnly(2024, 10, 13), rubRate.EffectiveDate);
            });
        }

        [Fact]
        public async Task GetRatesRangeAsync_ResolvesBatchWithTriangulation()
        {
            await ExecuteScopeAsync(async serviceProvider =>
            {
                var appSettingsService = serviceProvider.GetRequiredService<IAppSettingsService>();
                await appSettingsService.UpdateAsync(new AppSettingsDto
                {
                    Id = AppSettingsConstants.DefaultAppSettingsId,
                    CurrencySyncBaseCurrencyId = CurrencyConstants.RUB
                });

                var historyService = serviceProvider.GetRequiredService<ICurrencyHistoryService>();
                var resolutionService = serviceProvider.GetRequiredService<ICurrencyRateResolutionService>();

                await historyService.UpsertRatesAsync(
                    CurrencyConstants.USD,
                    [
                        new DateValueDto { Date = new DateOnly(2024, 11, 1), Value = 90m },
                        new DateValueDto { Date = new DateOnly(2024, 11, 4), Value = 90m }
                    ]);

                await historyService.UpsertRatesAsync(
                    CurrencyConstants.EUR,
                    [
                        new DateValueDto { Date = new DateOnly(2024, 11, 1), Value = 99m },
                        new DateValueDto { Date = new DateOnly(2024, 11, 4), Value = 99m }
                    ]);

                // Triangulate EUR relative to USD via RUB: 99 / 90 = 1.1
                var ratesMap = await resolutionService.GetCurrenciesHistoriesAsync(
                    [CurrencyConstants.EUR, CurrencyConstants.USD],
                    [new DateOnly(2024, 11, 3)],
                    CurrencyConstants.USD);

                Assert.Equal(1.1m, ratesMap[(CurrencyConstants.EUR, new DateOnly(2024, 11, 3))]);
                Assert.Equal(1m, ratesMap[(CurrencyConstants.USD, new DateOnly(2024, 11, 3))]);
            });
        }
    }
}

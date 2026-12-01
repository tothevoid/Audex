using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Audex.Application.DTO.Common;
using Audex.Application.DTO.Currencies;
using Audex.Application.Interfaces.Common;
using Audex.Application.Interfaces.Currencies;
using Audex.Application.Interfaces.Integrations.Currency;
using Audex.Application.Interfaces.Localization;
using Audex.Application.Interfaces.Transactions;
using Audex.Application.Services.Currencies;
using Audex.Infrastructure.Constants;
using Moq;
using Xunit;

namespace Audex.Application.Tests.Services.Currencies
{
    public class CurrencyHistoryBackfillServiceTests
    {
        [Fact]
        public async Task LoadHistoryInRangeAsync_FetchesFromGrabberAndUpsertsToRub()
        {
            var currencyServiceMock = new Mock<ICurrencyService>();
            currencyServiceMock
                .Setup(service => service.GetByIdAsync(CurrencyConstants.USD))
                .ReturnsAsync(new CurrencyDto { Id = CurrencyConstants.USD, Name = "USD", Rate = 95m });

            var grabberMock = new Mock<ICurrencyHistoryGrabber>();
            grabberMock
                .Setup(grabber => grabber.FetchHistoricalRatesAsync(
                    "USD",
                    new DateOnly(2024, 1, 1),
                    new DateOnly(2024, 1, 10),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<DateValueDto>
                {
                    new() { Date = new DateOnly(2024, 1, 9), Value = 90.5m }
                });

            var historyServiceMock = new Mock<ICurrencyHistoryService>();
            historyServiceMock
                .Setup(service => service.UpsertRatesAsync(
                    CurrencyConstants.USD,
                    It.IsAny<IEnumerable<DateValueDto>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            var transactionsServiceMock = new Mock<ITransactionsService>();

            var backfillService = new CurrencyHistoryBackfillService(
                currencyServiceMock.Object,
                historyServiceMock.Object,
                grabberMock.Object,
                transactionsServiceMock.Object,
                CreateAppSettingsServiceMock().Object,
                new Mock<ILocalizationService>().Object);

            var count = await backfillService.LoadHistoryInRangeAsync(
                CurrencyConstants.USD,
                new DateOnly(2024, 1, 1),
                new DateOnly(2024, 1, 10));

            Assert.Equal(1, count);
            historyServiceMock.Verify(service => service.UpsertRatesAsync(
                CurrencyConstants.USD,
                It.Is<IEnumerable<DateValueDto>>(rates => rates.Count() == 1),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task EnsureRecentHistoryFilledAsync_BackfillsFromEarliestTransactionDate()
        {
            var earliestTransactionDate = new DateOnly(2023, 6, 15);
            var expectedStartDate = earliestTransactionDate.AddDays(-7);
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            var currencyServiceMock = new Mock<ICurrencyService>();
            currencyServiceMock
                .Setup(service => service.GetAllAsync())
                .ReturnsAsync(new List<CurrencyDto>
                {
                    new() { Id = CurrencyConstants.RUB, Name = "RUB", Rate = 1m },
                    new() { Id = CurrencyConstants.USD, Name = "USD", Rate = 95m }
                });

            var transactionsServiceMock = new Mock<ITransactionsService>();
            transactionsServiceMock
                .Setup(service => service.GetEarliestDateAsync())
                .ReturnsAsync(earliestTransactionDate);

            var historyServiceMock = new Mock<ICurrencyHistoryService>();
            historyServiceMock
                .Setup(service => service.GetDateBoundsAsync(
                    CurrencyConstants.USD,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((null, null));

            historyServiceMock
                .Setup(service => service.UpsertRatesAsync(
                    CurrencyConstants.USD,
                    It.IsAny<IEnumerable<DateValueDto>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            var grabberMock = new Mock<ICurrencyHistoryGrabber>();
            grabberMock
                .Setup(grabber => grabber.FetchHistoricalRatesAsync(
                    "USD",
                    expectedStartDate,
                    today,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<DateValueDto>
                {
                    new() { Date = expectedStartDate, Value = 84m }
                });

            var backfillService = new CurrencyHistoryBackfillService(
                currencyServiceMock.Object,
                historyServiceMock.Object,
                grabberMock.Object,
                transactionsServiceMock.Object,
                CreateAppSettingsServiceMock().Object,
                new Mock<ILocalizationService>().Object);

            var count = await backfillService.EnsureRecentHistoryFilledAsync();

            Assert.Equal(1, count);
            grabberMock.Verify(grabber => grabber.FetchHistoricalRatesAsync(
                "USD",
                expectedStartDate,
                today,
                It.IsAny<CancellationToken>()), Times.Once);
        }

        private static Mock<IAppSettingsService> CreateAppSettingsServiceMock()
        {
            var appSettingsMock = new Mock<IAppSettingsService>();
            appSettingsMock.Setup(service => service.GetAsync())
                .ReturnsAsync(new AppSettingsDto
                {
                    Id = AppSettingsConstants.DefaultAppSettingsId,
                    CurrencySyncBaseCurrencyId = CurrencyConstants.RUB
                });
            return appSettingsMock;
        }
    }
}

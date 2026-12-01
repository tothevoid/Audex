using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Audex.Application.DTO.Common;
using Audex.Application.DTO.Currencies;
using Audex.Application.Integrations.Currency;
using Audex.Application.Interfaces.Common;
using Audex.Application.Interfaces.Localization;
using Audex.Infrastructure.Constants;
using Moq;
using Moq.Protected;
using Xunit;

namespace Audex.Application.Tests.Integrations.Currency
{
    public class CbrCurrencyHistoryGrabberTests
    {
        [Fact]
        public async Task FetchHistoricalRatesAsync_ParsesXmlDynamicResponse()
        {
            var valFullXml = """
                <?xml version="1.0" encoding="windows-1251"?>
                <Valuta name="Foreign Currency Market Lib">
                    <Item ID="R01235">
                        <Name>Доллар США</Name>
                        <ISO_Char_Code>USD</ISO_Char_Code>
                        <ParentCode>R01235</ParentCode>
                    </Item>
                </Valuta>
                """;

            var dynamicXml = """
                <?xml version="1.0" encoding="windows-1251"?>
                <ValCurs ID="R01235" DateRange1="10.10.2024" DateRange2="14.10.2024" name="Foreign Currency Market Dynamic">
                    <Record Date="10.10.2024" Id="R01235">
                        <Nominal>1</Nominal>
                        <Value>96,5000</Value>
                    </Record>
                    <Record Date="11.10.2024" Id="R01235">
                        <Nominal>1</Nominal>
                        <Value>97,1234</Value>
                    </Record>
                </ValCurs>
                """;

            var handlerMock = new Mock<HttpMessageHandler>();
            handlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.Is<HttpRequestMessage>(request => request.RequestUri!.ToString().Contains("XML_valFull.asp")),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(() => new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(valFullXml, Encoding.UTF8, "application/xml")
                });

            handlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.Is<HttpRequestMessage>(request => request.RequestUri!.ToString().Contains("XML_dynamic.asp")),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(() => new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(dynamicXml, Encoding.UTF8, "application/xml")
                });

            var factoryMock = new Mock<IHttpClientFactory>();
            factoryMock.Setup(factory => factory.CreateClient(It.IsAny<string>()))
                .Returns(() => new HttpClient(handlerMock.Object, disposeHandler: false));

            var grabber = new CbrCurrencyHistoryGrabber(
                factoryMock.Object,
                CreateAppSettingsServiceMock().Object,
                new Mock<ILocalizationService>().Object);

            var rates = await grabber.FetchHistoricalRatesAsync(
                "USD",
                new DateOnly(2024, 10, 10),
                new DateOnly(2024, 10, 14));

            Assert.Equal(2, rates.Count);
            Assert.Equal(new DateOnly(2024, 10, 10), rates[0].Date);
            Assert.Equal(96.5m, rates[0].Value);
            Assert.Equal(new DateOnly(2024, 10, 11), rates[1].Date);
            Assert.Equal(97.1234m, rates[1].Value);
        }

        [Fact]
        public async Task FetchHistoricalRatesAsync_ReturnsEmptyForRub()
        {
            var factoryMock = new Mock<IHttpClientFactory>();
            var grabber = new CbrCurrencyHistoryGrabber(
                factoryMock.Object,
                CreateAppSettingsServiceMock().Object,
                new Mock<ILocalizationService>().Object);

            var rates = await grabber.FetchHistoricalRatesAsync(
                "RUB",
                new DateOnly(2024, 10, 10),
                new DateOnly(2024, 10, 14));

            Assert.Empty(rates);
        }

        private static Mock<IAppSettingsService> CreateAppSettingsServiceMock()
        {
            var appSettingsMock = new Mock<IAppSettingsService>();
            appSettingsMock.Setup(service => service.GetAsync())
                .ReturnsAsync(new AppSettingsDto
                {
                    Id = AppSettingsConstants.DefaultAppSettingsId,
                    CurrencySyncBaseCurrencyId = CurrencyConstants.RUB,
                    CurrencySyncBaseCurrency = new CurrencyDto { Id = CurrencyConstants.RUB, Name = "RUB", Rate = 1m }
                });
            return appSettingsMock;
        }
    }
}

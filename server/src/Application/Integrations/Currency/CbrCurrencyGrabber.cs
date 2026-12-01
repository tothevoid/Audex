#nullable enable
using Audex.Application.Constants;
using Audex.Application.Integrations.Currency.Models;
using Audex.Application.Interfaces.Common;
using Audex.Application.Interfaces.Integrations.Currency;
using Audex.Application.Interfaces.Localization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Audex.Application.Integrations.Currency
{
    public class CbrCurrencyGrabber : ICurrencyGrabber
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IAppSettingsService _appSettingsService;
        private readonly ILocalizationService _localizer;

        public CbrCurrencyGrabber(
            IHttpClientFactory httpClientFactory,
            IAppSettingsService appSettingsService,
            ILocalizationService localizer)
        {
            _httpClientFactory = httpClientFactory;
            _appSettingsService = appSettingsService;
            _localizer = localizer;
        }

        public async Task<Dictionary<string, decimal>> GetRatesAsync(
            string mainCurrency,
            HashSet<string> requestedCurrencies,
            CancellationToken cancellationToken = default)
        {
            var settings = await _appSettingsService.GetAsync();
            var baseCurrency = settings.CurrencySyncBaseCurrency?.Name;
            if (string.IsNullOrWhiteSpace(baseCurrency))
            {
                throw new InvalidOperationException(_localizer.Get(LocalizationKeys.Currencies.CurrencySyncBaseNotConfigured));
            }

            var httpClient = _httpClientFactory.CreateClient();
            var response = await httpClient.GetAsync("https://www.cbr-xml-daily.ru/latest.js", cancellationToken);
            response.EnsureSuccessStatusCode();

            var currenciesInfo = await response.Content.ReadFromJsonAsync<CbrCurrencyResponse>(cancellationToken: cancellationToken);
            if (currenciesInfo?.Rates == null)
            {
                return new Dictionary<string, decimal>();
            }

            if (mainCurrency == baseCurrency)
            {
                return currenciesInfo
                    .Rates.Where(rateEntry => requestedCurrencies.Contains(rateEntry.Key))
                    .ToDictionary(rateEntry => rateEntry.Key, rateEntry => rateEntry.Value == 0 ? 0 : 1 / rateEntry.Value);
            }

            var mainCurrencyRate = currenciesInfo.Rates.FirstOrDefault(rateEntry =>
                rateEntry.Key == mainCurrency);

            if (mainCurrencyRate.Value == 0)
            {
                return new Dictionary<string, decimal>();
            }

            var rates = currenciesInfo
                .Rates.Where(rateEntry => requestedCurrencies.Contains(rateEntry.Key))
                .ToDictionary(rateEntry => rateEntry.Key, rateEntry => 
                    rateEntry.Value / mainCurrencyRate.Value);

            rates[baseCurrency] = mainCurrencyRate.Value;
            return rates;
        }
    }
}

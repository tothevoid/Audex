#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using Audex.Application.Constants;
using Audex.Application.DTO.Common;
using Audex.Application.Interfaces.Common;
using Audex.Application.Interfaces.Integrations.Currency;
using Audex.Application.Interfaces.Localization;
using Audex.Application.Utilities;
using Audex.Application.Utilities.Currencies;

namespace Audex.Application.Integrations.Currency
{
    public class CbrCurrencyHistoryGrabber : ICurrencyHistoryGrabber
    {
        private const string CurrencyDirectoryUrl = "https://www.cbr.ru/scripts/XML_valFull.asp";
        private static readonly ConcurrentDictionary<string, string> CurrencyCodeToCbrId = new(StringComparer.OrdinalIgnoreCase);

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IAppSettingsService _appSettingsService;
        private readonly ILocalizationService _localizer;

        static CbrCurrencyHistoryGrabber()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        public CbrCurrencyHistoryGrabber(
            IHttpClientFactory httpClientFactory,
            IAppSettingsService appSettingsService,
            ILocalizationService localizer)
        {
            _httpClientFactory = httpClientFactory;
            _appSettingsService = appSettingsService;
            _localizer = localizer;
        }

        public async Task<IReadOnlyList<DateValueDto>> FetchHistoricalRatesAsync(
            string currencyCode,
            DateOnly fromDate,
            DateOnly toDate,
            CancellationToken cancellationToken = default)
        {
            var settings = await _appSettingsService.GetAsync();
            var baseCurrency = settings.CurrencySyncBaseCurrency?.Name;
            if (string.IsNullOrWhiteSpace(baseCurrency))
            {
                throw new InvalidOperationException(_localizer.Get(LocalizationKeys.Currencies.CurrencySyncBaseNotConfigured));
            }

            var normalizedCode = CurrencyNormalizer.Normalize(currencyCode);
            if (string.IsNullOrWhiteSpace(normalizedCode) || normalizedCode == baseCurrency)
            {
                return Array.Empty<DateValueDto>();
            }

            var cbrCode = await ResolveCbrCodeAsync(normalizedCode, cancellationToken);
            if (string.IsNullOrWhiteSpace(cbrCode))
            {
                return Array.Empty<DateValueDto>();
            }

            var url = $"https://www.cbr.ru/scripts/XML_dynamic.asp?date_req1={fromDate:dd/MM/yyyy}&date_req2={toDate:dd/MM/yyyy}&VAL_NM_RQ={cbrCode}";
            var xmlDocument = await FetchXmlAsync(url, cancellationToken);
            if (xmlDocument?.Root == null)
            {
                return Array.Empty<DateValueDto>();
            }

            var rates = new List<DateValueDto>();
            foreach (var record in xmlDocument.Root.Elements("Record"))
            {
                var date = record.GetAttributeDateOnly("Date", "dd.MM.yyyy");
                var value = record.GetElementDecimal("Value");
                var nominal = record.GetElementDecimal("Nominal");

                if (date.HasValue && value.HasValue && nominal.HasValue && nominal.Value > 0)
                {
                    rates.Add(new DateValueDto
                    {
                        Date = date.Value,
                        Value = Math.Round(value.Value / nominal.Value, 6, MidpointRounding.AwayFromZero)
                    });
                }
            }

            return rates;
        }

        private async Task<string?> ResolveCbrCodeAsync(string currencyCode, CancellationToken cancellationToken)
        {
            if (CurrencyCodeToCbrId.TryGetValue(currencyCode, out var cachedCode))
            {
                return cachedCode;
            }

            var xmlDocument = await FetchXmlAsync(CurrencyDirectoryUrl, cancellationToken);
            if (xmlDocument?.Root == null)
            {
                return null;
            }

            foreach (var item in xmlDocument.Root.Elements("Item"))
            {
                var isoCode = item.GetElementValue("ISO_Char_Code");
                var parentCode = item.GetElementValue("ParentCode");
                var itemId = item.GetAttributeValue("ID");
                var cbrId = !string.IsNullOrWhiteSpace(parentCode) ? parentCode : itemId;

                if (!string.IsNullOrWhiteSpace(isoCode) && !string.IsNullOrWhiteSpace(cbrId))
                {
                    CurrencyCodeToCbrId.TryAdd(isoCode, cbrId);
                }
            }

            return CurrencyCodeToCbrId.TryGetValue(currencyCode, out var resolvedCode) ? resolvedCode : null;
        }

        private async Task<XDocument?> FetchXmlAsync(string url, CancellationToken cancellationToken)
        {
            var httpClient = _httpClientFactory.CreateClient();
            using var response = await httpClient.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var memoryStream = new MemoryStream();
            await stream.CopyToAsync(memoryStream, cancellationToken);
            memoryStream.Position = 0;

            return XDocument.Load(memoryStream);
        }
    }
}

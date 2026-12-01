#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Audex.Application.Interfaces.Currencies;
using Audex.WebApi.Mappings;
using Audex.WebApi.Models.Common;
using Audex.WebApi.Models.Currencies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Audex.WebApi.Controllers.Currencies
{
    [Produces("application/json")]
    [Route("[controller]")]
    [ApiController]
    [Authorize]
    public class CurrencyHistoryController : ControllerBase
    {
        private readonly ICurrencyRateResolutionService _currencyRateResolutionService;
        private readonly ICurrencyHistoryBackfillService _backfillService;
        private readonly WebApiMapper _mapper;

        public CurrencyHistoryController(
            ICurrencyRateResolutionService currencyRateResolutionService,
            ICurrencyHistoryBackfillService backfillService,
            WebApiMapper mapper)
        {
            _currencyRateResolutionService = currencyRateResolutionService;
            _backfillService = backfillService;
            _mapper = mapper;
        }

        [HttpGet(nameof(GetHistory))]
        public async Task<IEnumerable<ChartPointModel>> GetHistory(
            [FromQuery] Guid currencyId,
            [FromQuery] DateOnly fromDate,
            [FromQuery] DateOnly toDate,
            CancellationToken cancellationToken = default)
        {
            var points = await _currencyRateResolutionService.GetCurrencyHistoryAsync(
                currencyId,
                fromDate,
                toDate,
                cancellationToken: cancellationToken);

            return _mapper.Map(points);
        }

        [HttpGet(nameof(GetRate))]
        public async Task<ResolvedCurrencyRateModel> GetRate(
            [FromQuery] Guid currencyId,
            [FromQuery] DateOnly date,
            CancellationToken cancellationToken = default)
        {
            var resolved = await _currencyRateResolutionService.GetRateOnDateAsync(
                currencyId,
                date,
                cancellationToken: cancellationToken);

            return _mapper.Map(resolved);
        }

        [HttpPost(nameof(LoadHistoryInRange))]
        public async Task<ActionResult<int>> LoadHistoryInRange(
            [FromBody] CurrencyHistoryBackfillRequestModel request,
            CancellationToken cancellationToken = default)
        {
            if (request.CurrencyId == Guid.Empty || request.FromDate > request.ToDate)
            {
                return BadRequest();
            }

            var updatedCount = await _backfillService.LoadHistoryInRangeAsync(
                request.CurrencyId,
                request.FromDate,
                request.ToDate,
                cancellationToken);

            return Ok(updatedCount);
        }
    }
}

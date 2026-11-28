using System.Threading.Tasks;
using Audex.Application.DTO.Common;
using Audex.Application.Interfaces.Common;
using Audex.WebApi.Mappings;
using Audex.WebApi.Models.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Audex.WebApi.Controllers.Common
{
    [Produces("application/json")]
    [Route("[controller]")]
    [ApiController]
    [Authorize]
    public class AppSettingsController : ControllerBase
    {
        private readonly IAppSettingsService _appSettingsService;
        private readonly WebApiMapper _mapper;

        public AppSettingsController(
            IAppSettingsService appSettingsService,
            WebApiMapper mapper)
        {
            _appSettingsService = appSettingsService;
            _mapper = mapper;
        }

        [HttpGet]
        public async Task<AppSettingsModel> GetAsync()
        {
            var settings = await _appSettingsService.GetAsync();
            return _mapper.Map(settings);
        }

        [HttpPatch]
        public async Task<OperationResultDto<bool>> UpdateAsync(AppSettingsModel model)
        {
            var settingsDto = _mapper.Map(model);
            return await _appSettingsService.UpdateAsync(settingsDto);
        }
    }
}

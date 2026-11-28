using System.Threading.Tasks;
using Audex.Application.DTO.Common;

namespace Audex.Application.Interfaces.Common
{
    public interface IAppSettingsService
    {
        Task<AppSettingsDto> GetAsync();

        Task<OperationResultDto<bool>> UpdateAsync(AppSettingsDto settingsDto);
    }
}

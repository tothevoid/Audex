using Audex.Infrastructure.Constants;
using Audex.Infrastructure.Entities.Common;
using Audex.Infrastructure.Interfaces.Utilitary;

namespace Audex.Infrastructure.Data
{
    public class AppSettingsGenerator : IDataGenerator<AppSettings>
    {
        public AppSettings[] Generate()
        {
            return new AppSettings[]
            {
                new()
                {
                    Id = AppSettingsConstants.DefaultAppSettingsId,
                    CurrencySyncBaseCurrencyId = null
                }
            };
        }
    }
}

#nullable enable
using System.Threading.Tasks;
using Audex.Application.DTO.Currencies;
using Audex.Application.DTO.Securities;
using Audex.Infrastructure.Interfaces.Messages;
using Audex.Shared.Constants;

namespace Audex.Application.Services.Common
{
    internal static class ServerEventPublishing
    {
        public static Task PublishScheduledTaskStartedAsync(this IServerNotifier notifier, string taskName) =>
            notifier.SendToGroupAsync(
                ServerNotificationGroups.Scheduler,
                ServerNotificationEvents.ScheduledTaskStarted,
                taskName);

        public static Task PublishQuotesRecalculatedAsync(this IServerNotifier notifier, QuotesRecalculatedDto payload) =>
            notifier.SendToGroupAsync(
                ServerNotificationGroups.BrokerQuotes,
                ServerNotificationEvents.QuotesRecalculated,
                payload);

        public static Task PublishCurrencyRatesUpdatedAsync(this IServerNotifier notifier, CurrencyRatesUpdatedDto payload) =>
            notifier.SendToAllAsync(ServerNotificationEvents.CurrencyRatesUpdated, payload);
    }
}

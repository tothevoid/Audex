#nullable enable
using System.Threading.Tasks;
using Audex.Shared.Constants;
using Microsoft.AspNetCore.SignalR;

namespace Audex.Infrastructure.Messages
{
    public class ServerMessagesHub : Hub
    {
        private const string UnknownEventGroup = "UnknownEventGroup";

        public Task JoinEventGroupAsync(string? groupName)
        {
            return Groups.AddToGroupAsync(Context.ConnectionId, GetAllowedEventGroup(groupName));
        }

        public Task LeaveEventGroupAsync(string? groupName)
        {
            return Groups.RemoveFromGroupAsync(Context.ConnectionId, GetAllowedEventGroup(groupName));
        }

        private static string GetAllowedEventGroup(string? groupName)
        {
            if (groupName is ServerNotificationGroups.Scheduler
                or ServerNotificationGroups.BrokerQuotes
                or ServerNotificationGroups.CurrencyRates)
            {
                return groupName;
            }

            throw new HubException(UnknownEventGroup);
        }
    }
}

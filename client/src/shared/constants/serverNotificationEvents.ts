export const ServerNotificationEvents = {
    NotificationReceived: "NotificationReceived",
    NotificationRead: "NotificationRead",
    AllNotificationsRead: "AllNotificationsRead",
    QuotesRecalculated: "QuotesRecalculated",
    CurrencyRatesUpdated: "CurrencyRatesUpdated",
    ScheduledTaskStarted: "ScheduledTaskStarted",
    ScheduledTaskExecutionRecorded: "ScheduledTaskExecutionRecorded",
    ToastReceived: "ToastReceived"
} as const;

export type ServerNotificationEventName = typeof ServerNotificationEvents[keyof typeof ServerNotificationEvents];

export const ServerNotificationEventGroups: ReadonlyMap<string, string> = new Map([
    [ServerNotificationEvents.ScheduledTaskStarted, "Scheduler"],
    [ServerNotificationEvents.QuotesRecalculated, "BrokerQuotes"]
]);

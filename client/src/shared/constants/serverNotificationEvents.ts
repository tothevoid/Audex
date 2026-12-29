import type { CurrencyRatesUpdatedEventPayload } from "@/models/currencies/CurrencyRateHistory";
import type { NotificationEntityResponse } from "@/models/notifications/NotificationEntity";
import type { TaskExecutionRecordedPayload } from "@/models/scheduler/TaskExecutionRecordedPayload";
import type { QuotesRecalculatedEventPayload } from "@/models/securities/QuotesRecalculatedEventPayload";
import type { ServerToastPayload } from "@/models/toasts/ServerToastPayload";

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

export interface ServerNotificationEventArguments {
    [ServerNotificationEvents.NotificationReceived]: [notification: NotificationEntityResponse];
    [ServerNotificationEvents.NotificationRead]: [notificationId: string];
    [ServerNotificationEvents.AllNotificationsRead]: [];
    [ServerNotificationEvents.QuotesRecalculated]: [payload: QuotesRecalculatedEventPayload];
    [ServerNotificationEvents.CurrencyRatesUpdated]: [payload: CurrencyRatesUpdatedEventPayload];
    [ServerNotificationEvents.ScheduledTaskStarted]: [taskName: string];
    [ServerNotificationEvents.ScheduledTaskExecutionRecorded]: [payload: TaskExecutionRecordedPayload];
    [ServerNotificationEvents.ToastReceived]: [payload: ServerToastPayload];
}

export const ServerNotificationEventGroups: ReadonlyMap<ServerNotificationEventName, string> = new Map([
    [ServerNotificationEvents.ScheduledTaskStarted, "Scheduler"],
    [ServerNotificationEvents.QuotesRecalculated, "BrokerQuotes"],
    [ServerNotificationEvents.CurrencyRatesUpdated, "CurrencyRates"]
]);

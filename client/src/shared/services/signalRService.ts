import * as signalR from "@microsoft/signalr";
import config from "@/config";
import { getAccessToken } from "@/api/tokenStorage";
import {
    ServerNotificationEventGroups, ServerNotificationEvents,
    type ServerNotificationEventArguments, type ServerNotificationEventName,
} from "@/shared/constants/serverNotificationEvents";

type SignalREventHandler<EventName extends ServerNotificationEventName> =
    (...eventArguments: ServerNotificationEventArguments[EventName]) => void | Promise<void>;

type SignalREventListeners = {
    [EventName in ServerNotificationEventName]?: Set<SignalREventHandler<EventName>>;
};

interface EventGroupMembership {
    joined: boolean;
    synchronizing: boolean;
}

class SignalRService {
    private connection: signalR.HubConnection | null = null;
    private connectingPromise: Promise<void> | null = null;
    private readonly listeners: SignalREventListeners = {};
    private readonly groupMemberships = new Map<string, EventGroupMembership>();

    private getOrCreateConnection(): signalR.HubConnection {
        if (this.connection) {
            return this.connection;
        }

        const newConnection = new signalR.HubConnectionBuilder()
            .withUrl(`${config.api.URL}/messages`, {
                accessTokenFactory: () => getAccessToken() ?? ""
            })
            .withAutomaticReconnect()
            .configureLogging(signalR.LogLevel.Warning)
            .build();

        newConnection.onreconnecting(() => {
            if (this.connection === newConnection) {
                // Automatic reconnect can reuse the HubConnection with fresh server memberships.
                this.groupMemberships.clear();
            }
        });

        newConnection.onreconnected((connectionId?: string) => {
            if (this.connection !== newConnection) {
                return;
            }

            console.info("SignalR reconnected successfully. ConnectionId:", connectionId);
            this.reconcileActiveEventGroups(newConnection);
        });

        newConnection.onclose(() => {
            if (this.connection === newConnection) {
                this.groupMemberships.clear();
                this.connectingPromise = null;
            }
        });

        // Keep group dispatchers attached to consume in-flight messages after the last listener leaves.
        const dispatchedEvents = Object.values(ServerNotificationEvents).filter(
            (eventName) => ServerNotificationEventGroups.has(eventName) || this.listeners[eventName],
        );
        for (const eventName of dispatchedEvents) {
            this.attachHubHandler(newConnection, eventName);
        }

        this.connection = newConnection;
        return newConnection;
    }

    private attachHubHandler<EventName extends ServerNotificationEventName>(connection: signalR.HubConnection, eventName: EventName): void {
        connection.on(eventName, (...eventArguments: ServerNotificationEventArguments[EventName]) => {
            if (this.connection === connection) {
                this.dispatchMessage(eventName, ...eventArguments);
            }
        });
    }

    private hasGroupListeners(groupName: string): boolean {
        for (const [eventName, eventGroupName] of ServerNotificationEventGroups) {
            if (eventGroupName === groupName && this.listeners[eventName]) {
                return true;
            }
        }

        return false;
    }

    private async reconcileEventGroupAsync(connection: signalR.HubConnection, groupName: string): Promise<void> {
        if (this.connection !== connection || connection.state !== signalR.HubConnectionState.Connected) {
            return;
        }

        const membership = this.groupMemberships.get(groupName) ?? { joined: false, synchronizing: false };
        if (membership.synchronizing) {
            return;
        }

        this.groupMemberships.set(groupName, membership);
        membership.synchronizing = true;
        try {
            let shouldJoin = this.hasGroupListeners(groupName);
            while (
                membership.joined !== shouldJoin &&
                connection.state === signalR.HubConnectionState.Connected
            ) {
                await connection.invoke(shouldJoin ? "JoinEventGroupAsync" : "LeaveEventGroupAsync", groupName);
                if (this.groupMemberships.get(groupName) !== membership) {
                    return;
                }

                membership.joined = shouldJoin;
                shouldJoin = this.hasGroupListeners(groupName);
            }
        } catch (error: unknown) {
            if (this.groupMemberships.get(groupName) === membership) {
                console.error(`Failed to update SignalR membership for group "${groupName}":`, error);
            }
        } finally {
            membership.synchronizing = false;
        }
    }

    private reconcileActiveEventGroups(connection: signalR.HubConnection): void {
        const activeGroupNames = new Set<string>();
        for (const [eventName, groupName] of ServerNotificationEventGroups) {
            if (this.listeners[eventName]) {
                activeGroupNames.add(groupName);
            }
        }

        for (const groupName of activeGroupNames) {
            void this.reconcileEventGroupAsync(connection, groupName);
        }
    }

    private dispatchMessage<EventName extends ServerNotificationEventName>(
        eventName: EventName,
        ...eventArguments: ServerNotificationEventArguments[EventName]
    ): void {
        const eventListeners = this.listeners[eventName];
        if (!eventListeners || eventListeners.size === 0) {
            return;
        }

        eventListeners.forEach((listener) => {
            try {
                const result = listener(...eventArguments);
                if (result && typeof result.catch === "function") {
                    result.catch((error: unknown) => {
                        console.error(`Error in SignalR listener for event "${eventName}":`, error);
                    });
                }
            } catch (error: unknown) {
                console.error(`Error executing SignalR listener for event "${eventName}":`, error);
            }
        });
    }

    public async startAsync(): Promise<void> {
        const connection = this.getOrCreateConnection();

        if (
            connection.state === signalR.HubConnectionState.Connected ||
            connection.state === signalR.HubConnectionState.Reconnecting
        ) {
            return;
        }

        if (this.connectingPromise) {
            return this.connectingPromise;
        }

        this.connectingPromise = connection
            .start()
            .then(() => {
                this.connectingPromise = null;
                this.reconcileActiveEventGroups(connection);
            })
            .catch((error: unknown) => {
                this.connectingPromise = null;
                console.error("Failed to connect to SignalR hub:", error);
            });

        return this.connectingPromise;
    }

    public async stopAsync(): Promise<void> {
        if (this.connectingPromise) {
            try {
                await this.connectingPromise;
            } catch (error: unknown) {
                console.warn("SignalR connection failed while awaiting teardown:", error);
            }
        }

        const connection = this.connection;
        if (!connection) {
            return;
        }

        try {
            if (
                connection.state === signalR.HubConnectionState.Connected ||
                connection.state === signalR.HubConnectionState.Connecting ||
                connection.state === signalR.HubConnectionState.Reconnecting
            ) {
                await connection.stop();
            }
        } catch (error: unknown) {
            console.error("Error stopping SignalR connection:", error);
        } finally {
            if (this.connection === connection) {
                this.connection = null;
                this.connectingPromise = null;
                this.groupMemberships.clear();
            }
        }
    }

    public on<EventName extends ServerNotificationEventName>(eventName: EventName, handler: SignalREventHandler<EventName>): void {
        const groupName = ServerNotificationEventGroups.get(eventName);
        let eventListeners = this.listeners[eventName];
        if (!eventListeners) {
            eventListeners = this.listeners[eventName] = new Set<SignalREventHandler<ServerNotificationEventName>>();

            if (this.connection && groupName === undefined) {
                this.attachHubHandler(this.connection, eventName);
            }
        }

        const firstListener = eventListeners.size === 0;
        eventListeners.add(handler);
        if (firstListener && this.connection && groupName !== undefined) {
            void this.reconcileEventGroupAsync(this.connection, groupName);
        }
    }

    public off<EventName extends ServerNotificationEventName>(eventName: EventName, handler: SignalREventHandler<EventName>): void {
        const eventListeners = this.listeners[eventName];
        if (!eventListeners) {
            return;
        }

        eventListeners.delete(handler);

        if (eventListeners.size > 0) {
            return;
        }

        delete this.listeners[eventName];
        if (!this.connection) {
            return;
        }
        const groupName = ServerNotificationEventGroups.get(eventName);
        if (groupName !== undefined) {
            void this.reconcileEventGroupAsync(this.connection, groupName);
            return;
        }

        this.connection.off(eventName);
    }

    public getConnectionState(): signalR.HubConnectionState {
        return this.connection ? this.connection.state : signalR.HubConnectionState.Disconnected;
    }
}

export const signalRService = new SignalRService();
export default signalRService;

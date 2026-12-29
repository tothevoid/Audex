import * as signalR from "@microsoft/signalr";
import config from "@/config";
import { getAccessToken } from "@/api/tokenStorage";
import { ServerNotificationEventGroups } from "@/shared/constants/serverNotificationEvents";

type SignalREventHandler<TPayload = unknown> = (payload: TPayload) => void | Promise<void>;

interface EventGroupMembership {
    joined: boolean;
    synchronizing: boolean;
}

class SignalRService {
    private connection: signalR.HubConnection | null = null;
    private connectingPromise: Promise<void> | null = null;
    private readonly listeners: Map<string, Set<SignalREventHandler<never>>> = new Map();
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
        for (const eventName of new Set([...ServerNotificationEventGroups.keys(), ...this.listeners.keys()])) {
            this.attachHubHandler(newConnection, eventName);
        }

        this.connection = newConnection;
        return newConnection;
    }

    private attachHubHandler(connection: signalR.HubConnection, eventName: string): void {
        connection.on(eventName, (payload: unknown) => {
            if (this.connection === connection) {
                this.dispatchMessage(eventName, payload);
            }
        });
    }

    private async reconcileEventGroupAsync(connection: signalR.HubConnection, eventName: string): Promise<void> {
        const groupName = ServerNotificationEventGroups.get(eventName);
        if (!groupName || this.connection !== connection || connection.state !== signalR.HubConnectionState.Connected) {
            return;
        }

        const membership = this.groupMemberships.get(eventName) ?? { joined: false, synchronizing: false };
        if (membership.synchronizing) {
            return;
        }

        this.groupMemberships.set(eventName, membership);
        membership.synchronizing = true;
        try {
            let shouldJoin = this.listeners.has(eventName);
            while (
                membership.joined !== shouldJoin &&
                connection.state === signalR.HubConnectionState.Connected
            ) {
                await connection.invoke(shouldJoin ? "JoinEventGroupAsync" : "LeaveEventGroupAsync", groupName);
                if (this.groupMemberships.get(eventName) !== membership) {
                    return;
                }

                membership.joined = shouldJoin;
                shouldJoin = this.listeners.has(eventName);
            }
        } catch (error: unknown) {
            if (this.groupMemberships.get(eventName) === membership) {
                console.error(`Failed to update SignalR membership for group "${groupName}":`, error);
            }
        } finally {
            membership.synchronizing = false;
        }
    }

    private reconcileActiveEventGroups(connection: signalR.HubConnection): void {
        for (const eventName of this.listeners.keys()) {
            void this.reconcileEventGroupAsync(connection, eventName);
        }
    }

    private dispatchMessage(eventName: string, payload: unknown): void {
        const eventListeners = this.listeners.get(eventName);
        if (!eventListeners || eventListeners.size === 0) {
            return;
        }

        eventListeners.forEach((listener) => {
            try {
                const result = listener(payload as never);
                if (result && typeof (result as Promise<void>).catch === "function") {
                    (result as Promise<void>).catch((error: unknown) => {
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

    public on<TPayload = unknown>(eventName: string, handler: SignalREventHandler<TPayload>): void {
        let eventListeners = this.listeners.get(eventName);
        if (!eventListeners) {
            eventListeners = new Set();
            this.listeners.set(eventName, eventListeners);

            if (this.connection && !ServerNotificationEventGroups.has(eventName)) {
                this.attachHubHandler(this.connection, eventName);
            }
        }

        const firstListener = eventListeners.size === 0;
        eventListeners.add(handler as SignalREventHandler<never>);
        if (firstListener && this.connection) {
            void this.reconcileEventGroupAsync(this.connection, eventName);
        }
    }

    public off<TPayload = unknown>(eventName: string, handler: SignalREventHandler<TPayload>): void {
        const eventListeners = this.listeners.get(eventName);
        if (!eventListeners) {
            return;
        }

        eventListeners.delete(handler as SignalREventHandler<never>);

        if (eventListeners.size > 0) {
            return;
        }

        this.listeners.delete(eventName);
        if (!this.connection) {
            return;
        }
        if (ServerNotificationEventGroups.has(eventName)) {
            void this.reconcileEventGroupAsync(this.connection, eventName);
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

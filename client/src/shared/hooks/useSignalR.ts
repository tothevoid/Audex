import { useEffect, useRef } from "react";
import { signalRService } from "@/shared/services/signalRService";
import type {
    ServerNotificationEventArguments,
    ServerNotificationEventName,
} from "@/shared/constants/serverNotificationEvents";

export function useSignalR<EventName extends ServerNotificationEventName>(
    eventName: EventName,
    handler: (...eventArguments: ServerNotificationEventArguments[EventName]) => Promise<void> | void,
): void {
    const handlerRef = useRef(handler);
    useEffect(() => {
        handlerRef.current = handler;
    });

    useEffect(() => {
        const handleEvent = (...eventArguments: ServerNotificationEventArguments[EventName]) => handlerRef.current(...eventArguments);

        signalRService.on(eventName, handleEvent);

        return () => {
            signalRService.off(eventName, handleEvent);
        };
    }, [eventName]);
}

export default useSignalR;

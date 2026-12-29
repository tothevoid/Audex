import { useCallback } from "react";
import { useSignalR } from "./useSignalR";
import type { TaskExecutionRecordedPayload } from "@/models/scheduler/TaskExecutionRecordedPayload";
import { ServerNotificationEvents } from "@/shared/constants/serverNotificationEvents";

export interface SchedulerEventsHandlers {
    onTaskStarted?: (taskName: string) => void;
    onTaskExecutionRecorded?: (payload: TaskExecutionRecordedPayload) => void;
}

export const useSchedulerEvents = ({
    onTaskStarted,
    onTaskExecutionRecorded,
}: SchedulerEventsHandlers): void => {
    const handleTaskStarted = useCallback((taskName: string) => {
        if (!taskName) {
            return;
        }

        onTaskStarted?.(taskName);
    }, [onTaskStarted]);

    const handleTaskExecutionRecorded = useCallback((payload: TaskExecutionRecordedPayload) => {
        if (!payload) {
            return;
        }

        onTaskExecutionRecorded?.(payload);
    }, [onTaskExecutionRecorded]);

    useSignalR(ServerNotificationEvents.ScheduledTaskStarted, handleTaskStarted);
    useSignalR(ServerNotificationEvents.ScheduledTaskExecutionRecorded, handleTaskExecutionRecorded);
};

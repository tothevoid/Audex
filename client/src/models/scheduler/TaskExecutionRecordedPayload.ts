import type { ScheduledTaskExecutionStatus } from "./ScheduledTaskEntity";

export interface TaskExecutionRecordedPayload {
    taskName: string;
    status: ScheduledTaskExecutionStatus;
    durationMs: number;
    errorMessage?: string;
}

export type SemanticTone = "default" | "success" | "danger" | "info" | "warning" | "neutral" | "primary";

export interface SemanticToneStyle {
    bg: string;
    color: string;
    borderColor: string;
}

export const SEMANTIC_TONE_STYLES: Record<SemanticTone, SemanticToneStyle> = {
    default: {
        bg: "action_primary",
        color: "white",
        borderColor: "action_primary",
    },
    success: {
        bg: "status_success_bg",
        color: "status_success",
        borderColor: "status_success_border",
    },
    danger: {
        bg: "status_danger_bg",
        color: "status_danger",
        borderColor: "status_danger_border",
    },
    info: {
        bg: "status_info_bg",
        color: "status_info",
        borderColor: "status_info_border",
    },
    warning: {
        bg: "status_warning_bg",
        color: "status_warning",
        borderColor: "status_warning_border",
    },
    neutral: {
        bg: "background_secondary",
        color: "text_secondary",
        borderColor: "border_primary",
    },
    primary: {
        bg: "status_success_bg",
        color: "action_primary",
        borderColor: "status_success_border",
    },
};

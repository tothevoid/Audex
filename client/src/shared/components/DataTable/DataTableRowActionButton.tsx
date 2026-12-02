import React, { ReactNode } from "react";
import { Button, Icon } from "@chakra-ui/react";

export interface DataTableRowActionButtonProps {
    icon: ReactNode;
    onClick: () => void;
    title?: string;
    iconColor?: string;
    disabled?: boolean;
}

export const DataTableRowActionButton: React.FC<DataTableRowActionButtonProps> = ({
    icon,
    onClick,
    title,
    iconColor = "card_action_icon_primary",
    disabled = false,
}) => {
    return (
        <Button
            borderColor="background_secondary"
            background="button_background_secondary"
            size="sm"
            title={title}
            disabled={disabled}
            onClick={onClick}
        >
            <Icon color={iconColor}>{icon}</Icon>
        </Button>
    );
};

export default DataTableRowActionButton;

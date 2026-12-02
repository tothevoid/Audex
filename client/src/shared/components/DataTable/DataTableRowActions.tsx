import React, { ReactNode } from "react";
import { HStack } from "@chakra-ui/react";
import { MdDelete, MdEdit } from "react-icons/md";
import DataTableRowActionButton from "./DataTableRowActionButton";

export interface DataTableRowActionsProps {
    extraActions?: ReactNode;
    onEdit?: () => void;
    onDelete?: () => void;
}

export const DataTableRowActions: React.FC<DataTableRowActionsProps> = ({
    extraActions,
    onEdit,
    onDelete,
}) => {
    return (
        <HStack gap={1.5} justify="flex-end">
            {extraActions}
            {onEdit && (
                <DataTableRowActionButton
                    icon={<MdEdit />}
                    onClick={onEdit}
                />
            )}
            {onDelete && (
                <DataTableRowActionButton
                    icon={<MdDelete />}
                    iconColor="card_action_icon_danger"
                    onClick={onDelete}
                />
            )}
        </HStack>
    );
};

export default DataTableRowActions;

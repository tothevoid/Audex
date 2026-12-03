import React from "react";
import {
    Box,
    DatePicker as ChakraDatePicker,
    IconButton,
} from "@chakra-ui/react";
import { LuCalendar, LuX } from "react-icons/lu";

export interface DatePickerControlProps {
    placeholder?: string;
    disabled: boolean;
    isClearable: boolean;
    hasSelectedDate: boolean;
}

export const DatePickerControl: React.FC<DatePickerControlProps> = ({
    placeholder,
    disabled,
    isClearable,
    hasSelectedDate,
}) => {
    const showClearButton = isClearable && hasSelectedDate && !disabled;

    return (
        <ChakraDatePicker.Control position="relative" w="100%">
            <ChakraDatePicker.Input
                placeholder={placeholder}
                disabled={disabled}
                autoComplete="off"
                pr={showClearButton ? 14 : 9}
            />
            <Box
                position="absolute"
                right={1.5}
                top="50%"
                transform="translateY(-50%)"
                display="flex"
                alignItems="center"
                gap={0.5}
            >
                {showClearButton && (
                    <ChakraDatePicker.ClearTrigger asChild>
                        <IconButton
                            size="xs"
                            variant="ghost"
                            aria-label="Clear date"
                            color="text_secondary"
                            _hover={{ color: "text_primary" }}
                        >
                            <LuX size={14} />
                        </IconButton>
                    </ChakraDatePicker.ClearTrigger>
                )}
                <ChakraDatePicker.Trigger asChild>
                    <IconButton
                        size="xs"
                        variant="ghost"
                        disabled={disabled}
                        aria-label="Select date"
                        color="text_secondary"
                        _hover={{ color: "text_primary" }}
                    >
                        <LuCalendar size={15} />
                    </IconButton>
                </ChakraDatePicker.Trigger>
            </Box>
        </ChakraDatePicker.Control>
    );
};

export default DatePickerControl;

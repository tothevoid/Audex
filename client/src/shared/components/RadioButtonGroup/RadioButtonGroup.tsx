import { ReactNode } from "react";
import { Box, Button } from "@chakra-ui/react";
import { SEMANTIC_TONE_STYLES, SemanticTone } from "@/theme";

export type RadioButtonGroupTone = Extract<SemanticTone, "default" | "success" | "danger">;

export interface RadioButtonGroupOption<TValue> {
    value: TValue;
    label: string;
    icon?: ReactNode;
    tone?: RadioButtonGroupTone;
}

export interface RadioButtonGroupProps<TValue> {
    options: RadioButtonGroupOption<TValue>[];
    value: TValue;
    onChange: (value: TValue) => void;
    size?: "sm" | "md";
}

const SIZE_HEIGHT: Record<"sm" | "md", string> = {
    sm: "30px",
    md: "34px",
};

export const RadioButtonGroup = <TValue extends string | number>({
    options,
    value,
    onChange,
    size = "md",
}: RadioButtonGroupProps<TValue>) => {
    return (
        <Box
            role="radiogroup"
            display="grid"
            gridTemplateColumns={`repeat(${options.length}, 1fr)`}
            gap={1}
            w="100%"
            p="3px"
            bg="background_secondary"
            borderWidth="1px"
            borderColor="border_primary"
            borderRadius="md"
        >
            {options.map((option) => {
                const isSelected = option.value === value;
                const activeStyles = SEMANTIC_TONE_STYLES[option.tone ?? "default"];

                return (
                    <Button
                        key={String(option.value)}
                        type="button"
                        role="radio"
                        aria-checked={isSelected}
                        size={size === "sm" ? "xs" : "sm"}
                        variant="ghost"
                        h={SIZE_HEIGHT[size]}
                        borderRadius="sm"
                        borderWidth="1px"
                        borderColor={isSelected ? activeStyles.borderColor : "transparent"}
                        bg={isSelected ? activeStyles.bg : "transparent"}
                        color={isSelected ? activeStyles.color : "text_secondary"}
                        fontWeight={isSelected ? "semibold" : "medium"}
                        _hover={{
                            bg: isSelected ? activeStyles.bg : "background_primary",
                            color: isSelected ? activeStyles.color : "text_primary",
                        }}
                        onClick={() => onChange(option.value)}
                    >
                        {option.icon}
                        {option.label}
                    </Button>
                );
            })}
        </Box>
    );
};

export default RadioButtonGroup;

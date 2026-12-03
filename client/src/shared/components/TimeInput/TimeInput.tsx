import React, { useState } from 'react';
import { Box, Input, InputProps } from '@chakra-ui/react';
import { PatternFormat } from 'react-number-format';
import { LuClock } from 'react-icons/lu';

export interface TimeInputProps
    extends Omit<InputProps, 'onChange' | 'value' | 'defaultValue' | 'type' | 'mask'> {
    value: string;
    onChange: (value: string) => void;
    showSeconds?: boolean;
    maxW?: string | number;
}

const TIME_PATTERN_WITH_SECONDS = /^([01]\d|2[0-3]):([0-5]\d):([0-5]\d)$/;
const TIME_PATTERN_HOURS_MINUTES = /^([01]\d|2[0-3]):([0-5]\d)$/;

const clampSegment = (raw: string, max: number): string => {
    const parsed = Number.parseInt(raw, 10);
    if (Number.isNaN(parsed)) {
        return '00';
    }
    const clamped = Math.min(parsed, max);
    return String(clamped).padStart(2, '0');
};

const normalizeTime = (raw: string, showSeconds: boolean): string | null => {
    const digits = raw.replace(/\D/g, '');
    if (!digits) {
        return null;
    }

    const hours = clampSegment(digits.slice(0, 2), 23);
    const minutes = clampSegment(digits.slice(2, 4) || '0', 59);
    if (!showSeconds) {
        return `${hours}:${minutes}`;
    }

    const seconds = clampSegment(digits.slice(4, 6) || '0', 59);
    return `${hours}:${minutes}:${seconds}`;
};

export const TimeInput: React.FC<TimeInputProps> = ({
    value,
    onChange,
    showSeconds = false,
    maxW = '200px',
    width,
    minW,
    disabled,
    ...rest
}) => {
    const [draftValue, setDraftValue] = useState<string | null>(null);
    const displayedValue = draftValue ?? value;

    const handleBlur = () => {
        if (draftValue !== null) {
            const normalized = normalizeTime(draftValue, showSeconds);
            if (normalized && normalized !== value) {
                onChange(normalized);
            }
        }
        setDraftValue(null);
    };

    return (
        <Box position="relative" width={width} minW={minW} maxW={maxW}>
            <PatternFormat
                customInput={Input}
                format={showSeconds ? '##:##:##' : '##:##'}
                mask="_"
                inputMode="numeric"
                value={displayedValue}
                onValueChange={(values) => {
                    const formatted = values.formattedValue;
                    setDraftValue(formatted);

                    const isValid = showSeconds
                        ? TIME_PATTERN_WITH_SECONDS.test(formatted)
                        : TIME_PATTERN_HOURS_MINUTES.test(formatted);

                    if (isValid) {
                        onChange(formatted);
                    }
                }}
                onBlur={handleBlur}
                disabled={disabled}
                placeholder={showSeconds ? '00:00:00' : '00:00'}
                fontVariantNumeric="tabular-nums"
                pr={8}
                backgroundColor="background_primary"
                color="text_primary"
                borderColor="border_primary"
                {...rest}
            />
            <Box
                position="absolute"
                right={2.5}
                top="50%"
                transform="translateY(-50%)"
                color="text_secondary"
                pointerEvents="none"
                display="flex"
                alignItems="center"
            >
                <LuClock size={14} />
            </Box>
        </Box>
    );
};

export default TimeInput;

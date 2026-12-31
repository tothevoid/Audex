import { Box, Input, InputProps, Text } from '@chakra-ui/react';
import { type Ref } from 'react';
import { NumericFormat } from 'react-number-format';
import { Controller, Control, FieldValues, Path } from 'react-hook-form';
import { useTranslation } from 'react-i18next';
import { formatNumberToWords } from '@/shared/utilities/formatters/numberWordsFormatter';

interface MoneyInputOptions
    extends Omit<InputProps, 'name' | 'defaultValue' | 'value' | 'onChange' | 'onBlur' | 'type'> {
    currency: string;
    placeholder?: string;
    showWordsHelper?: boolean;
    decimalScale?: number;
    allowNegative?: boolean;
    allowEmpty?: boolean;
    disabled?: boolean;
    onNumberValueChange?: (value: number) => void;
}

type MoneyInputValue = number | '';

export interface MoneyInputProps<FormValues extends FieldValues> extends MoneyInputOptions {
    name: Path<FormValues>;
    control: Control<FormValues>;
}

export interface ControlledMoneyInputProps extends MoneyInputOptions {
    value: MoneyInputValue;
    onValueChange: (value: MoneyInputValue) => void;
}

interface MoneyInputFieldProps extends MoneyInputOptions {
    value: unknown;
    onValueChange: (value: MoneyInputValue, isInputEvent: boolean) => void;
    onBlur?: () => void;
    inputRef?: Ref<HTMLInputElement>;
}

const MoneyInputField = ({
    value,
    onValueChange,
    onBlur,
    inputRef,
    currency,
    placeholder = '0',
    showWordsHelper = true,
    decimalScale = 2,
    allowNegative = false,
    allowEmpty = false,
    disabled = false,
    onNumberValueChange,
    ...rest
}: MoneyInputFieldProps) => {
    const { t } = useTranslation();
    const numericValue = typeof value === 'number' ? value : parseFloat(String(value ?? '')) || 0;
    const inputValue = typeof value === 'number' || typeof value === 'string' ? value : '';

    return (
        <Box width="100%">
            <Box position="relative" width="100%">
                <NumericFormat
                    customInput={Input}
                    getInputRef={inputRef}
                    value={inputValue}
                    onValueChange={(values, sourceInfo) => {
                        const nextValue = allowEmpty && Number.isNaN(values.floatValue ?? NaN) ? '' : values.floatValue ?? 0;
                        const isInputEvent = sourceInfo.source === 'event';
                        onValueChange(nextValue, isInputEvent);
                        if (isInputEvent && nextValue !== '') onNumberValueChange?.(nextValue);
                    }}
                    onBlur={onBlur}
                    thousandSeparator=" "
                    decimalSeparator=","
                    decimalScale={decimalScale}
                    allowNegative={allowNegative}
                    placeholder={placeholder}
                    autoComplete="off"
                    disabled={disabled}
                    color="text_primary"
                    backgroundColor="background_primary"
                    borderColor="border_primary"
                    pr={currency ? '60px' : '12px'}
                    {...rest}
                />
                {currency && (
                    <Text
                        position="absolute"
                        right="12px"
                        top="50%"
                        transform="translateY(-50%)"
                        color="gray.400"
                        fontSize="sm"
                        fontWeight="medium"
                        pointerEvents="none"
                        userSelect="none"
                    >
                        {currency}
                    </Text>
                )}
            </Box>
            {showWordsHelper && numericValue >= 1000 && (
                <Text fontSize="xs" color="gray.400" mt={1}>
                    💡 {formatNumberToWords(numericValue, t)} {currency}
                </Text>
            )}
        </Box>
    );
};

export const MoneyInput = <FormValues extends FieldValues>({ name, control, ...options }: MoneyInputProps<FormValues>) => (
    <Controller name={name} control={control} render={({ field }) => (
        <MoneyInputField {...options} value={field.value} onValueChange={(value) => field.onChange(value)}
            onBlur={field.onBlur} inputRef={field.ref} />
    )} />
);

export const ControlledMoneyInput = ({ onValueChange, ...options }: ControlledMoneyInputProps) => (
    <MoneyInputField {...options} onValueChange={(value, isInputEvent) => {
        if (isInputEvent) onValueChange(value);
    }} />
);

export default MoneyInput;

import { Control, Controller, FieldValues, Path, PathValue } from "react-hook-form";
import { RadioButtonGroup, RadioButtonGroupOption } from "./RadioButtonGroup";

export interface FormRadioButtonGroupProps<
    TValue extends string | number,
    TFieldValues extends FieldValues = FieldValues,
    TName extends Path<TFieldValues> = Path<TFieldValues>,
> {
    name: TName;
    control: Control<TFieldValues>;
    options: RadioButtonGroupOption<TValue>[];
    valueSelector?: (fieldValue: PathValue<TFieldValues, TName>) => TValue;
    fieldValueSelector?: (option: RadioButtonGroupOption<TValue>) => PathValue<TFieldValues, TName>;
    size?: "sm" | "md";
}

export const FormRadioButtonGroup = <
    TValue extends string | number,
    TFieldValues extends FieldValues = FieldValues,
    TName extends Path<TFieldValues> = Path<TFieldValues>,
>({
    name,
    control,
    options,
    valueSelector,
    fieldValueSelector,
    size,
}: FormRadioButtonGroupProps<TValue, TFieldValues, TName>) => {
    return (
        <Controller
            name={name}
            control={control}
            render={({ field }) => {
                const selectedValue = valueSelector
                    ? valueSelector(field.value)
                    : (field.value as TValue);

                return (
                    <RadioButtonGroup<TValue>
                        options={options}
                        value={selectedValue}
                        size={size}
                        onChange={(nextValue) => {
                            const selectedOption = options.find((option) => option.value === nextValue);
                            if (!selectedOption) {
                                return;
                            }

                            const nextFieldValue = fieldValueSelector
                                ? fieldValueSelector(selectedOption)
                                : (selectedOption.value as PathValue<TFieldValues, TName>);

                            field.onChange(nextFieldValue);
                        }}
                    />
                );
            }}
        />
    );
};

export default FormRadioButtonGroup;

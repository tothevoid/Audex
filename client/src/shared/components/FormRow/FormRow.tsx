import { Children, ReactNode } from "react";
import { Box } from "@chakra-ui/react";

export interface FormRowProps {
    children: ReactNode;
    columns?: number;
    gap?: number | string;
    mt?: number | string;
}

export const FormRow = ({
    children,
    columns,
    gap = 4,
    mt = 4,
}: FormRowProps) => {
    const childCount = Math.max(Children.toArray(children).length, 1);
    const resolvedColumns = columns ?? childCount;

    return (
        <Box
            display="grid"
            gridTemplateColumns={{
                base: "1fr",
                sm: `repeat(${resolvedColumns}, 1fr)`,
            }}
            gap={gap}
            mt={mt}
        >
            {children}
        </Box>
    );
};

export default FormRow;

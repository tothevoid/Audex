import { usePlotArea, useYAxisScale } from "recharts";

export const ZeroSplitGradients = ({ gradientId }: { gradientId: string }) => {
    const plotArea = usePlotArea();
    const verticalScale = useYAxisScale();
    const zeroPosition = verticalScale?.(0);

    if (!plotArea || plotArea.height <= 0 || zeroPosition === undefined) {
        return null;
    }

    const zeroOffset = (zeroPosition - plotArea.y) / plotArea.height;
    const gradientCoordinates = {
        gradientUnits: "userSpaceOnUse",
        x1: 0,
        x2: 0,
        y1: plotArea.y,
        y2: plotArea.y + plotArea.height,
    } as const;

    return (
        <defs>
            <linearGradient id={`${gradientId}-fill`} {...gradientCoordinates}>
                <stop offset={0} stopColor="var(--chakra-colors-gain)" stopOpacity={0.35} />
                <stop offset={zeroOffset} stopColor="var(--chakra-colors-gain)" stopOpacity={0.05} />
                <stop offset={zeroOffset} stopColor="var(--chakra-colors-loss)" stopOpacity={0.05} />
                <stop offset={1} stopColor="var(--chakra-colors-loss)" stopOpacity={0.35} />
            </linearGradient>
            <linearGradient id={`${gradientId}-stroke`} {...gradientCoordinates}>
                <stop offset={zeroOffset} stopColor="var(--chakra-colors-gain)" />
                <stop offset={zeroOffset} stopColor="var(--chakra-colors-loss)" />
            </linearGradient>
        </defs>
    );
};

import React, { useId } from "react";
import { Box, HStack, Text } from "@chakra-ui/react";
import {
    ResponsiveContainer,
    AreaChart,
    Area,
    CartesianGrid,
    XAxis,
    YAxis,
    Tooltip,
    ReferenceLine,
} from "recharts";
import { useTranslation } from "react-i18next";
import { ZeroSplitGradients } from "@/shared/components/ZeroSplitGradients";
import { BrokerAccountPortfolioTimelinePointEntity } from "@/models/brokers/BrokerAccountPortfolioTimelinePointEntity";
import { formatMoneyByCurrencyCulture } from "@/shared/utilities/formatters/moneyFormatter";
import { formatChartAxisDate } from "@/shared/utilities/formatters/dateFormatter";
import { handleChartPointClick } from "@/shared/utilities/chartUtilities";
import { BrokerAccountPnLTooltip } from "./BrokerAccountPnLTooltip";
import { ChartPeriod } from "@/models/common/ChartPeriod";

interface Props {
    data: BrokerAccountPortfolioTimelinePointEntity[];
    currencyName: string;
    selectedPeriod: ChartPeriod;
    isPnlPositive: boolean;
    onPointClick?: (date: Date) => void;
}

export const BrokerAccountPnLSubChart: React.FC<Props> = ({
    data,
    currencyName,
    selectedPeriod,
    isPnlPositive,
    onPointClick,
}) => {
    const { t, i18n } = useTranslation();
    const gradientId = useId();

    return (
        <Box width="100%">
            {/* Subheader: Profit & Loss */}
            <HStack gap={2} pl="121px" mt={3} mb={1} alignItems="center">
                <Box
                    w="6px"
                    h="6px"
                    borderRadius="full"
                    backgroundColor={
                        isPnlPositive
                            ? "var(--chakra-colors-gain)"
                            : "var(--chakra-colors-loss)"
                    }
                />
                <Text
                    fontSize="xs"
                    fontWeight={600}
                    color="text_secondary"
                >
                    {t("broker_account_portfolio_chart_pnl_series")}
                </Text>
            </HStack>

            {/* Area Chart: Profit & Loss */}
            <Box width="100%" height="165px">
                <ResponsiveContainer width="100%" height="100%">
                    <AreaChart
                        syncId="brokerPortfolioTimeline"
                        data={data}
                        margin={{ top: 5, right: 12, left: 16, bottom: 14 }}
                        onClick={(event) =>
                            handleChartPointClick(event, data, onPointClick)
                        }
                    >
                        <ZeroSplitGradients gradientId={gradientId} />
                        <CartesianGrid
                            strokeDasharray="3 3"
                            stroke="var(--chakra-colors-border_primary)"
                            vertical={false}
                            syncWithTicks
                        />
                        <ReferenceLine
                            y={0}
                            ifOverflow="extendDomain"
                            stroke="var(--chakra-colors-border_primary)"
                            strokeDasharray="3 3"
                        />
                        <XAxis
                            dataKey="date"
                            stroke="var(--chakra-colors-text_secondary)"
                            fontSize={10}
                            tickLine={false}
                            axisLine={{
                                stroke: "var(--chakra-colors-border_primary)",
                            }}
                            minTickGap={45}
                            interval="equidistantPreserveStart"
                            dy={6}
                            tickFormatter={(dateString: string) => {
                                const parsedDate = new Date(dateString);
                                return formatChartAxisDate(
                                    parsedDate,
                                    selectedPeriod,
                                    i18n
                                );
                            }}
                        />
                        <YAxis
                            domain={["auto", "auto"]}
                            niceTicks="adaptive"
                            tickCount={6}
                            interval={0}
                            padding={{ top: 8, bottom: 8 }}
                            stroke="var(--chakra-colors-text_secondary)"
                            fontSize={10}
                            tickLine={false}
                            axisLine={{
                                stroke: "var(--chakra-colors-border_primary)",
                            }}
                            tickFormatter={(numericValue: number) =>
                                formatMoneyByCurrencyCulture(
                                    numericValue,
                                    currencyName,
                                    numericValue.toString().split(".")[1]?.length ?? 0
                                )
                            }
                            width={105}
                            dx={-4}
                        />
                        <Tooltip
                            content={
                                <BrokerAccountPnLTooltip
                                    currencyName={currencyName}
                                />
                            }
                        />
                        <Area
                            type="monotone"
                            dataKey="profitAndLoss"
                            stroke={`url(#${gradientId}-stroke)`}
                            strokeWidth={1.5}
                            fillOpacity={1}
                            fill={`url(#${gradientId}-fill)`}
                        />
                    </AreaChart>
                </ResponsiveContainer>
            </Box>
        </Box>
    );
};

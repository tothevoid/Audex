import React, { RefObject, useCallback, useImperativeHandle, useMemo, useRef, useState } from "react";
import { Box, Button, Flex, Stack } from "@chakra-ui/react";
import {
    Area,
    AreaChart,
    CartesianGrid,
    ResponsiveContainer,
    Tooltip,
    XAxis,
    YAxis,
} from "recharts";
import { useTranslation } from "react-i18next";
import { MdCloudDownload } from "react-icons/md";
import BaseModal from "@/shared/modals/BaseModal/BaseModal";
import { BaseModalRef } from "@/shared/utilities/modalUtilities";
import { ChartPeriodSelector } from "@/shared/components/ChartPeriodSelector";
import { ChartTooltipContainer, ChartTooltipHeader, ChartTooltipItem } from "@/shared/components/ChartTooltip";
import { LoadingChart } from "@/shared/components/LoadingChart/LoadingChart";
import Placeholder from "@/shared/components/Placeholder/Placeholder";
import { CurrencyEntity } from "@/models/currencies/CurrencyEntity";
import { useUserProfile } from "@/features/UserProfileSettingsModal/hooks/UserProfileContext";
import { useBackfillCurrencyHistoryMutation, useCurrencyHistory } from "@/shared/hooks/queries/useCurrencyHistory";
import { convertToDateOnly, parseIsoDateOnly } from "@/shared/utilities/dateUtils";
import { formatChartAxisDate, formatChartTooltipDate, ChartPeriod } from "@/shared/utilities/formatters/dateFormatter";
import { formatMoneyByCurrencyCulture } from "@/shared/utilities/formatters/moneyFormatter";
import { CHART_THEME_COLORS } from "@/shared/constants/chartColors";
import { notify } from "@/shared/components/Toaster";

export interface CurrencyHistoryModalRef {
    openForCurrency: (currency: CurrencyEntity) => void;
    closeModal: () => void;
}

interface CurrencyHistoryModalProps {
    modalRef: RefObject<CurrencyHistoryModalRef | null>;
}

const CURRENCY_HISTORY_PERIODS: readonly ChartPeriod[] = [
    ChartPeriod.Month1,
    ChartPeriod.Month6,
    ChartPeriod.Year1,
    ChartPeriod.Year5,
];

const getStartDateForPeriod = (endDate: Date, period: ChartPeriod): Date => {
    const startDate = new Date(endDate);
    switch (period) {
        case ChartPeriod.Month1:
            startDate.setMonth(startDate.getMonth() - 1);
            return startDate;
        case ChartPeriod.Month6:
            startDate.setMonth(startDate.getMonth() - 6);
            return startDate;
        case ChartPeriod.Year5:
            startDate.setFullYear(startDate.getFullYear() - 5);
            return startDate;
        case ChartPeriod.Year1:
        default:
            startDate.setFullYear(startDate.getFullYear() - 1);
            return startDate;
    }
};

interface ChartSeriesPoint {
    date: string;
    formattedDate: string;
    value: number;
}

const CurrencyHistoryModal: React.FC<CurrencyHistoryModalProps> = ({ modalRef }) => {
    const { t, i18n } = useTranslation();
    const { user } = useUserProfile();
    const baseModalRef = useRef<BaseModalRef>(null);

    const [selectedCurrency, setSelectedCurrency] = useState<CurrencyEntity | null>(null);
    const [selectedPeriod, setSelectedPeriod] = useState<ChartPeriod>(ChartPeriod.Year1);
    const [isOpen, setIsOpen] = useState(false);

    useImperativeHandle(modalRef, () => ({
        openForCurrency: (currency: CurrencyEntity) => {
            setSelectedCurrency(currency);
            setSelectedPeriod(ChartPeriod.Year1);
            setIsOpen(true);
            baseModalRef.current?.openModal();
        },
        closeModal: () => {
            setIsOpen(false);
            baseModalRef.current?.closeModal();
        },
    }));

    const { fromDate, toDate } = useMemo(() => {
        const end = new Date();
        const start = getStartDateForPeriod(end, selectedPeriod);

        return {
            fromDate: convertToDateOnly(start),
            toDate: convertToDateOnly(end),
        };
    }, [selectedPeriod]);

    const { data: historyPoints = [], isLoading } = useCurrencyHistory(
        selectedCurrency?.id,
        fromDate,
        toDate,
        isOpen && Boolean(selectedCurrency?.id)
    );

    const backfillMutation = useBackfillCurrencyHistoryMutation();

    const chartData: ChartSeriesPoint[] = useMemo(() => {
        return historyPoints.map((point) => {
            const parsedDate = parseIsoDateOnly(point.date);
            return {
                date: point.date,
                formattedDate: parsedDate
                    ? formatChartTooltipDate(parsedDate, selectedPeriod, i18n)
                    : point.date,
                value: point.value,
            };
        });
    }, [historyPoints, selectedPeriod, i18n]);

    const handleBackfill = useCallback(async () => {
        if (!selectedCurrency) {
            return;
        }

        const loadedCount = await backfillMutation.mutateAsync({
            currencyId: selectedCurrency.id,
            fromDate,
            toDate,
        });

        notify.success(
            t("currency_history_backfill_success_title"),
            t("currency_history_backfill_success_desc", {
                currency: selectedCurrency.name,
                count: loadedCount,
            })
        );
    }, [selectedCurrency, backfillMutation, fromDate, toDate, t]);

    const quoteCurrencyName = user.currency.name;

    return (
        <BaseModal
            ref={baseModalRef}
            maxW="820px"
            visibilityChanged={(open) => setIsOpen(open)}
            title={
                selectedCurrency
                    ? t("currency_history_modal_title", {
                          currency: selectedCurrency.name,
                          quoteCurrency: quoteCurrencyName,
                      })
                    : t("currency_history_title")
            }
        >
            <Stack key={selectedCurrency?.id} gap={4}>
                <Flex justify="space-between" align="center" flexWrap="wrap" gap={3}>
                    <ChartPeriodSelector
                        periods={CURRENCY_HISTORY_PERIODS}
                        selectedPeriod={selectedPeriod}
                        onSelectPeriod={setSelectedPeriod}
                        size="sm"
                    />

                    <Button
                        size="sm"
                        variant="outline"
                        loading={backfillMutation.isPending}
                        onClick={handleBackfill}
                    >
                        <MdCloudDownload />
                        {t("currency_history_backfill_button")}
                    </Button>
                </Flex>

                <LoadingChart isLoading={isLoading} height="320px">
                    {chartData.length === 0 ? (
                        <Placeholder text={t("currency_history_empty")} />
                    ) : (
                        <Box h="320px" w="100%" minW={0}>
                            <ResponsiveContainer width="100%" height="100%">
                                <AreaChart data={chartData} margin={{ top: 10, right: 16, left: 0, bottom: 10 }}>
                                    <defs>
                                        <linearGradient id="currencyHistoryFill" x1="0" y1="0" x2="0" y2="1">
                                            <stop offset="5%" stopColor="var(--chakra-colors-action_primary)" stopOpacity={0.35} />
                                            <stop offset="95%" stopColor="var(--chakra-colors-action_primary)" stopOpacity={0} />
                                        </linearGradient>
                                    </defs>
                                    <CartesianGrid strokeDasharray="3 3" stroke={CHART_THEME_COLORS.grid} opacity={0.5} />
                                    <XAxis
                                        dataKey="date"
                                        tick={{ fill: CHART_THEME_COLORS.axisText, fontSize: 11 }}
                                        dy={6}
                                        tickFormatter={(dateString: string) => {
                                            const parsedDate = parseIsoDateOnly(dateString);
                                            return parsedDate
                                                ? formatChartAxisDate(parsedDate, selectedPeriod, i18n)
                                                : dateString;
                                        }}
                                        minTickGap={30}
                                        stroke={CHART_THEME_COLORS.axisLine}
                                    />
                                    <YAxis
                                        domain={["auto", "auto"]}
                                        tick={{ fill: CHART_THEME_COLORS.axisText, fontSize: 11 }}
                                        stroke={CHART_THEME_COLORS.axisLine}
                                        width={64}
                                    />
                                    <Tooltip
                                        content={({ active, payload }) => {
                                            if (!active || !payload?.length) {
                                                return null;
                                            }

                                            const point = payload[0].payload as ChartSeriesPoint;
                                            return (
                                                <ChartTooltipContainer minW="160px">
                                                    <ChartTooltipHeader title={point.formattedDate} />
                                                    <ChartTooltipItem
                                                        label={selectedCurrency?.name ?? ""}
                                                        value={formatMoneyByCurrencyCulture(point.value, quoteCurrencyName, 4)}
                                                        isBold
                                                    />
                                                </ChartTooltipContainer>
                                            );
                                        }}
                                    />
                                    <Area
                                        type="monotone"
                                        dataKey="value"
                                        stroke="var(--chakra-colors-action_primary)"
                                        strokeWidth={2}
                                        fillOpacity={1}
                                        fill="url(#currencyHistoryFill)"
                                    />
                                </AreaChart>
                            </ResponsiveContainer>
                        </Box>
                    )}
                </LoadingChart>
            </Stack>
        </BaseModal>
    );
};

export default CurrencyHistoryModal;

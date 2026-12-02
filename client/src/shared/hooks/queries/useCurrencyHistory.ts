import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
    backfillCurrencyHistoryAsync,
    getCurrencyHistoryAsync,
    getCurrencyRateOnDateAsync,
} from "@/api/currencies/currencyHistoryApi";
import { queryKeys } from "@/shared/constants/queryKeys";

export const useCurrencyHistory = (
    currencyId: string | undefined,
    fromDate: string,
    toDate: string,
    enabled = true
) => {
    return useQuery({
        queryKey: queryKeys.currencyHistory.byRange(currencyId ?? "", fromDate, toDate),
        queryFn: () => getCurrencyHistoryAsync(currencyId!, fromDate, toDate),
        enabled: Boolean(currencyId) && enabled,
    });
};

export const useCurrencyRateOnDate = (
    currencyId: string | undefined,
    date: string | undefined,
    enabled = true
) => {
    return useQuery({
        queryKey: queryKeys.currencyHistory.rateOnDate(currencyId ?? "", date ?? ""),
        queryFn: () => getCurrencyRateOnDateAsync(currencyId!, date!),
        enabled: Boolean(currencyId) && Boolean(date) && enabled,
        staleTime: 5 * 60 * 1000,
    });
};

export const useBackfillCurrencyHistoryMutation = () => {
    const queryClient = useQueryClient();

    return useMutation({
        mutationFn: ({ currencyId, fromDate, toDate }: { currencyId: string; fromDate: string; toDate: string }) =>
            backfillCurrencyHistoryAsync(currencyId, fromDate, toDate),
        onSuccess: (_data, variables) => {
            queryClient.invalidateQueries({
                queryKey: queryKeys.currencyHistory.byCurrency(variables.currencyId),
            });
        },
    });
};

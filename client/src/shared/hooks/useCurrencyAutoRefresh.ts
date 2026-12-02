import { useCallback } from "react";
import { useQueryClient } from "@tanstack/react-query";
import { useSignalR } from "@/shared/hooks/useSignalR";
import { ServerNotificationEvents } from "@/shared/constants/serverNotificationEvents";
import { queryKeys } from "@/shared/constants/queryKeys";
import { CurrencyRatesUpdatedEventPayload } from "@/models/currencies/CurrencyRateHistory";

export const useCurrencyAutoRefresh = (onUpdated?: () => Promise<void> | void): void => {
    const queryClient = useQueryClient();

    const handleCurrencyRatesUpdated = useCallback(async () => {
        await queryClient.invalidateQueries({ queryKey: queryKeys.currencies.all });
        await queryClient.invalidateQueries({ queryKey: queryKeys.currencyHistory.all });
        if (onUpdated) {
            await onUpdated();
        }
    }, [queryClient, onUpdated]);

    useSignalR<CurrencyRatesUpdatedEventPayload>(
        ServerNotificationEvents.CurrencyRatesUpdated,
        handleCurrencyRatesUpdated
    );
};

import { getAllEntities, getEntity, getEntityByConfig } from "@/api/basicApi";
import { ChartPoint } from "@/models/common/ChartPoint";
import { ResolvedCurrencyRate } from "@/models/currencies/CurrencyRateHistory";

const baseUrl = "CurrencyHistory";

export const getCurrencyHistoryAsync = async (
    currencyId: string,
    fromDate: string,
    toDate: string
): Promise<ChartPoint[]> => {
    return await getAllEntities<ChartPoint>(
        `${baseUrl}/GetHistory`,
        { currencyId, fromDate, toDate }
    );
};

export const getCurrencyRateOnDateAsync = async (
    currencyId: string,
    date: string
): Promise<ResolvedCurrencyRate> => {
    const response = await getEntity<ResolvedCurrencyRate>(
        `${baseUrl}/GetRate`,
        { currencyId, date }
    );

    return response ?? {
        requestedDate: date,
        effectiveDate: null,
        rate: 1,
    };
};

export const backfillCurrencyHistoryAsync = async (
    currencyId: string,
    fromDate: string,
    toDate: string
): Promise<number> => {
    const response = await getEntityByConfig<number>(
        `${baseUrl}/LoadHistoryInRange`,
        { currencyId, fromDate, toDate }
    );

    return response ?? 0;
};

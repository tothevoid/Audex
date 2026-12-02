export interface ResolvedCurrencyRate {
    requestedDate: string;
    effectiveDate: string | null;
    rate: number;
}

export interface CurrencyRatesUpdatedEventPayload {
    date: string;
}

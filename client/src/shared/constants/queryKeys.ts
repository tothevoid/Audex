export const queryKeys = {
    currencies: {
        all: ['currencies'] as const,
    },
    currencyHistory: {
        all: ['currencyHistory'] as const,
        byCurrency: (currencyId: string) =>
            ['currencyHistory', currencyId] as const,
        byRange: (currencyId: string, fromDate: string, toDate: string) =>
            ['currencyHistory', currencyId, fromDate, toDate] as const,
        rateOnDate: (currencyId: string, date: string) =>
            ['currencyHistory', currencyId, 'rateOnDate', date] as const,
    },
    accounts: {
        all: ['accounts'] as const,
    },
    transactionTypes: {
        all: ['transactionTypes'] as const,
    },
    banks: {
        all: ['banks'] as const,
    },
    accountTypes: {
        all: ['accountTypes'] as const,
    },
    brokerAccountTypes: {
        all: ['brokerAccountTypes'] as const,
    },
    brokers: {
        all: ['brokers'] as const,
    },
    cryptoProviders: {
        all: ['cryptoProviders'] as const,
    },
    securityTypes: {
        all: ['securityTypes'] as const,
    },
};

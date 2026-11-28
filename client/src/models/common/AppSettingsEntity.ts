import { BaseEntity } from "@/models/common/BaseEntity";
import { CurrencyEntity } from "@/models/currencies/CurrencyEntity";
import { Nullable } from "@/shared/utilities/nullable";

export interface AppSettingsEntity extends BaseEntity {
    currencySyncBaseCurrencyId: Nullable<string>;
    currencySyncBaseCurrency: Nullable<CurrencyEntity>;
}

import { BaseEntity } from "@/models/common/BaseEntity";
import { AccountEntity, AccountEntityResponse } from "@/models/accounts/AccountEntity";
import { Nullable } from "@/shared/utilities/nullable";
import { TransactionTypeEntity } from "./TransactionTypeEntity";

export interface CommonTransactionEntity extends BaseEntity {
    name: string;
    amount: number;
    cashback: number;
    isSystem: boolean;
}

export interface TransactionEntityRequest extends CommonTransactionEntity {
    date: string;
    accountId: string;
    transactionTypeId: string;
}

export interface TransactionEntity extends CommonTransactionEntity {
    convertedAmount?: Nullable<number>;
    convertedCashback?: Nullable<number>;
    date: Date;
    account: AccountEntity;
    transactionType: TransactionTypeEntity;
}

export interface TransactionEntityResponse extends CommonTransactionEntity {
    convertedAmount: Nullable<number>;
    convertedCashback: Nullable<number>;
    date: string;
    account: AccountEntityResponse;
    transactionType: TransactionTypeEntity;
}

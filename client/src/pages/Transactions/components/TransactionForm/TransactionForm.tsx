import React, { Fragment, useCallback, useEffect, useMemo } from 'react';
import { Field, Input, Text } from '@chakra-ui/react';
import { LuMinus, LuPlus } from 'react-icons/lu';
import { zodResolver } from '@hookform/resolvers/zod';
import { getTransactionValidationSchema, TransactionFormInput } from './TransactionValidationSchema';
import { useForm, useWatch } from 'react-hook-form';
import { useTranslation } from 'react-i18next';
import { TransactionEntity } from '@/models/transactions/TransactionEntity';
import CollectionSelect from '@/shared/components/CollectionSelect/CollectionSelect';
import { FormRadioButtonGroup, RadioButtonGroupOption } from '@/shared/components/RadioButtonGroup';
import { FormRow } from '@/shared/components/FormRow';
import DateSelect from '@/shared/components/DateSelect/DateSelect';
import MoneyInput from '@/shared/components/MoneyInput/MoneyInput';
import { useAccounts } from '@/shared/hooks/queries/useAccounts';
import { useTransactionTypes } from '@/shared/hooks/queries/useTransactionTypes';
import { useCurrencyRateOnDate } from '@/shared/hooks/queries/useCurrencyHistory';
import { useUserProfile } from '@/features/UserProfileSettingsModal/hooks/UserProfileContext';
import { convertToDateOnly, parseIsoDateOnly } from '@/shared/utilities/dateUtils';
import { formatDate } from '@/shared/utilities/formatters/dateFormatter';
import { formatMoneyByCurrencyCulture } from '@/shared/utilities/formatters/moneyFormatter';
import { generateGuid } from '@/shared/utilities/idUtilities';
import { findEntityById } from '@/shared/utilities/arrayUtilities';
import { Nullable } from '@/shared/utilities/nullable';
import { SetSubmitHandler } from '@/pages/Transactions/modals/NewTransactionModal/NewTransactionModal';

interface ModalProps {
	setSubmitHandler: SetSubmitHandler
	transaction?: Nullable<TransactionEntity>
	onTransactionSaved: (transaction: TransactionEntity) => Promise<void>
}

enum TransactionDirection {
	Income = "income",
	Spent = "spent",
}

const TransactionForm: React.FC<ModalProps> = ({ transaction, onTransactionSaved, setSubmitHandler }: ModalProps) => {
	const { t, i18n } = useTranslation();
	const { user } = useUserProfile();
	const { data: accounts = [] } = useAccounts();
	const { data: transactionTypes = [] } = useTransactionTypes();

	const transactionOptions = useMemo(() => [
		{ label: t("entity_transaction_direction_outcome"), value: TransactionDirection.Spent },
		{ label: t("entity_transaction_direction_income"), value: TransactionDirection.Income },
	], [t]);

	const getDefaultTransactionFormValues = useCallback(() => {
		const amount = transaction?.amount ?
			Math.abs(transaction.amount) :
			0;

		const defaultDirectionValue = transaction && transaction.amount > 0
			? TransactionDirection.Income
			: TransactionDirection.Spent;
		const direction = transactionOptions.find((option) => option.value === defaultDirectionValue)!;

		const initialAccount = transaction?.account
			? findEntityById(accounts, transaction.account.id, transaction.account)
			: null!;

		return {
			id: transaction?.id ?? generateGuid(),
			name: transaction?.name ?? "",
			date: transaction?.date ?? new Date(),
			amount,
			account: initialAccount,
			direction,
			cashback: transaction?.cashback ?? 0,
			isSystem: transaction?.isSystem ?? false,
			transactionType: transaction?.transactionType ?? null!
		};
	}, [transaction, accounts, transactionOptions]);

	const validationSchema = useMemo(() => getTransactionValidationSchema(t), [t]);

	const { register, handleSubmit, control, formState: { errors }, reset } = useForm<TransactionFormInput>({
		resolver: zodResolver(validationSchema),
		mode: "onBlur",
		defaultValues: getDefaultTransactionFormValues()
	});

	useEffect(() => {
		reset(getDefaultTransactionFormValues());
	}, [transaction, reset, getDefaultTransactionFormValues]);

	const onTransactionSaveClick = useCallback(async (formTransaction: TransactionFormInput) => {
		const multiplier = formTransaction.direction.value === TransactionDirection.Income ?
			1 :
			-1;

		const transactionEntity: TransactionEntity = {
			id: formTransaction.id!,
			name: formTransaction.name,
			amount: multiplier * formTransaction.amount,
			account: findEntityById(accounts, formTransaction.account.id)!,
			isSystem: formTransaction.isSystem,
			date: formTransaction.date,
			cashback: formTransaction.cashback,
			transactionType: findEntityById(transactionTypes, formTransaction.transactionType.id)!,
		};

		await onTransactionSaved(transactionEntity);
	}, [onTransactionSaved, accounts, transactionTypes]);

	useEffect(() => {
		setSubmitHandler(handleSubmit, onTransactionSaveClick);
	}, [handleSubmit, onTransactionSaveClick, setSubmitHandler]);

	const selectedDirection = useWatch({ control, name: "direction" });
	const selectedAccount = useWatch({ control, name: "account" });
	const selectedDate = useWatch({ control, name: "date" });
	const watchedAmount = useWatch({ control, name: "amount" });
	const currentAccount = findEntityById(accounts, selectedAccount?.id);
	const currentCurrency = currentAccount?.currency.name ?? '';
	const userCurrencyName = user.currency.name;
	const isDifferentCurrency = Boolean(currentCurrency && userCurrencyName && currentCurrency !== userCurrencyName);
	const dateString = selectedDate instanceof Date && !Number.isNaN(selectedDate.getTime())
		? convertToDateOnly(selectedDate)
		: undefined;

	const { data: resolvedRate } = useCurrencyRateOnDate(
		currentAccount?.currency.id,
		dateString,
		isDifferentCurrency && Boolean(dateString)
	);

	const effectiveRate = resolvedRate?.rate ?? currentAccount?.currency.rate ?? 1;
	const effectiveDateObj = resolvedRate?.effectiveDate ? parseIsoDateOnly(resolvedRate.effectiveDate) : null;
	const convertedPreview = isDifferentCurrency && watchedAmount > 0
		? watchedAmount * effectiveRate
		: null;

	const directionControlOptions = useMemo<RadioButtonGroupOption<TransactionDirection>[]>(() => [
		{
			label: t("entity_transaction_direction_outcome"),
			value: TransactionDirection.Spent,
			icon: <LuMinus />,
			tone: "danger",
		},
		{
			label: t("entity_transaction_direction_income"),
			value: TransactionDirection.Income,
			icon: <LuPlus />,
			tone: "success",
		},
	], [t]);

	return (
		<Fragment>
			<Field.Root>
				<FormRadioButtonGroup
					name="direction"
					control={control}
					options={directionControlOptions}
					valueSelector={(direction) => direction.value as TransactionDirection}
					fieldValueSelector={(option) => ({ label: option.label, value: option.value })}
				/>
			</Field.Root>
			<Field.Root mt={4} invalid={!!errors.name}>
				<Field.Label>{t("entity_transaction_name")}</Field.Label>
				<Input {...register("name")} autoComplete="off" placeholder={t("entity_transaction_name_placeholder")} />
				<Field.ErrorText>{errors.name?.message}</Field.ErrorText>
			</Field.Root>
			<Field.Root mt={4} invalid={!!errors.account}>
				<Field.Label>{t("entity_transaction_account")}</Field.Label>
				<CollectionSelect name="account" control={control} placeholder={t("entity_transaction_account_placeholder")}
					collection={accounts}
					labelSelector={(accountItem) => accountItem.name}
					valueSelector={(accountItem) => accountItem.id}
					isOptionVisible={(accountItem) => accountItem.active} />
				<Field.ErrorText>{errors.account?.message}</Field.ErrorText>
			</Field.Root>
			<FormRow>
				<Field.Root invalid={!!errors.amount}>
					<Field.Label>{t("entity_transaction_money_quantity")}</Field.Label>
					<MoneyInput name="amount" control={control} currency={currentCurrency} placeholder='500' />
					{convertedPreview !== null && (
						<Text fontSize="xs" color="text_secondary" mt={1}>
							≈ {formatMoneyByCurrencyCulture(convertedPreview, userCurrencyName)} (
							{effectiveDateObj
								? t("transaction_historical_rate_on_date", {
									date: formatDate(effectiveDateObj, i18n, false),
									rate: formatMoneyByCurrencyCulture(effectiveRate, userCurrencyName, 4),
								})
								: t("transaction_historical_rate_current", {
									rate: formatMoneyByCurrencyCulture(effectiveRate, userCurrencyName, 4),
								})}
							)
						</Text>
					)}
					<Field.ErrorText>{errors.amount?.message}</Field.ErrorText>
				</Field.Root>
				{selectedDirection?.value === TransactionDirection.Spent && (
					<Field.Root invalid={!!errors.cashback}>
						<Field.Label>{t("entity_transaction_cashback")}</Field.Label>
						<MoneyInput name="cashback" control={control} currency={currentCurrency} placeholder='100' />
						<Field.ErrorText>{errors.cashback?.message}</Field.ErrorText>
					</Field.Root>
				)}
			</FormRow>
			<Field.Root mt={4} invalid={!!errors.date}>
				<Field.Label>{t("entity_transaction_date")}</Field.Label>
				<DateSelect name="date" control={control} />
				<Field.ErrorText>{errors.date?.message}</Field.ErrorText>
			</Field.Root>
			<Field.Root mt={4} invalid={!!errors.transactionType}>
				<Field.Label>{t("entity_transaction_transaction_type")}</Field.Label>
				<CollectionSelect name="transactionType" control={control} placeholder={t("entity_transaction_transaction_type_placeholder")}
					collection={transactionTypes}
					labelSelector={(transactionTypeItem) => transactionTypeItem.name}
					valueSelector={(transactionTypeItem) => transactionTypeItem.id}
					isOptionVisible={(transactionTypeItem) => transactionTypeItem.active} />
				<Field.ErrorText>{errors.transactionType?.message}</Field.ErrorText>
			</Field.Root>
		</Fragment>
	);
};

export default TransactionForm;
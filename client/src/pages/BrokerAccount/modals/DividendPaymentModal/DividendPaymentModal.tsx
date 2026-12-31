import { Button, Dialog, Field, Flex, Stack, Text } from "@chakra-ui/react";
import React, { RefObject, useCallback, useEffect, useMemo, useState } from "react";
import { useController, useForm, useWatch } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { useTranslation } from "react-i18next";
import BaseSelect from "@/shared/components/BaseSelect/BaseSelect";
import DateSelect from "@/shared/components/DateSelect/DateSelect";
import MoneyInput from "@/shared/components/MoneyInput/MoneyInput";
import { BaseModalRef } from "@/shared/utilities/modalUtilities";
import BaseFormModal from "@/shared/modals/BaseFormModal/BaseFormModal";
import { DividendPaymentFormInput, getDividendPaymentValidationSchema } from "./DividendPaymentValidationSchema";
import DividendTaxCalculator from "./DividendTaxCalculator";
import { DividendPaymentEntity } from "@/models/brokers/DividendPaymentEntity";
import { getAvailableDividends } from "@/api/securities/dividendApi";
import { AvailableDividendEntity, DividendEntity } from "@/models/securities/DividendEntity";
import { formatDate } from "@/shared/utilities/formatters/dateFormatter";
import { formatMoneyByCurrencyCulture } from "@/shared/utilities/formatters/moneyFormatter";
import { SecurityEntity } from "@/models/securities/SecurityEntity";
import { generateGuid } from "@/shared/utilities/idUtilities";
import { getBrokerAccounts } from "@/api/brokers/brokerAccountApi";
import { BrokerAccountEntity } from "@/models/brokers/BrokerAccountEntity";
import { findEntityById } from "@/shared/utilities/arrayUtilities";

export interface CreateDividendPaymentContext {
	brokerAccountId: string | null
}

export interface EditDividendPaymentContext {
	dividendPayment: DividendPaymentEntity
}

interface ModalProps {
	isGlobalBrokerAccount: boolean
	modalRef: RefObject<BaseModalRef | null>
	context: CreateDividendPaymentContext | EditDividendPaymentContext
	onSaved: (account: DividendPaymentEntity) => void
}

const DividendPaymentModal: React.FC<ModalProps> = ({
	isGlobalBrokerAccount,
	modalRef,
	context,
	onSaved
}: ModalProps) => {
	const { t, i18n } = useTranslation();

	const [brokerAccounts, setBrokerAccounts] = useState<BrokerAccountEntity[] | null>();

	const initialSecurity = useMemo(() => {
		return "dividendPayment" in context ? (context.dividendPayment?.dividend?.security ?? null) : null;
	}, [context]);
	const [selectedSecurity, setSelectedSecurity] = useState<SecurityEntity | null>(initialSecurity);
	const [calculatedTaxByGrossAmount, setCalculatedTaxByGrossAmount] = useState<Record<string, number>>();

	const [previousContext, setPreviousContext] = useState(context);
	if (context !== previousContext) {
		setPreviousContext(context);
		setSelectedSecurity(initialSecurity);
		setCalculatedTaxByGrossAmount(undefined);
	}

	const getFormDefaultValues = useCallback(() => {
		const dividendPayment = "dividendPayment" in context ? context.dividendPayment : null;
		const brokerAccount = "brokerAccountId" in context && context.brokerAccountId ? { id: context.brokerAccountId } : undefined;

		return {
			id: dividendPayment?.id ?? generateGuid(),
			brokerAccount: dividendPayment?.brokerAccount ?? brokerAccount,
			dividend: dividendPayment?.dividend,
			securitiesQuantity: dividendPayment?.securitiesQuantity ?? 0,
			tax: dividendPayment?.tax ?? 0,
			receivedAt: dividendPayment?.receivedAt ?? new Date(),
		};
	}, [context]);

	const validationSchema = useMemo(() => getDividendPaymentValidationSchema(t), [t]);

	const { reset, handleSubmit, control, setValue, formState: { errors, isSubmitted } } = useForm<DividendPaymentFormInput>({
		resolver: zodResolver(validationSchema),
		mode: "onBlur",
		defaultValues: getFormDefaultValues()
	});

	const { field: brokerAccountField } = useController({ control, name: 'brokerAccount' });
	const securitiesQuantity = useWatch({ control, name: 'securitiesQuantity' });
	const { field: { value: dividend, onChange: changeDividend } } = useController({ control, name: 'dividend' });
	const tax = useWatch({ control, name: 'tax' });

	const grossAmount = dividend && securitiesQuantity > 0 ? securitiesQuantity * dividend.amount : undefined;
	const netAmount = grossAmount === undefined ? undefined : grossAmount - tax;
	// A decimal per-share amount multiplied by the quantity can leave a rounding residue at 100% tax.
	const displayedNetAmount = netAmount !== undefined && Math.abs(netAmount) <= Number.EPSILON * Math.abs(tax)
		? 0
		: netAmount;
	const paymentCurrency = selectedSecurity?.currency.name;
	const displayedGrossAmount = grossAmount !== undefined && Number.isFinite(grossAmount) && paymentCurrency
		? formatMoneyByCurrencyCulture(grossAmount, paymentCurrency)
		: undefined;
	const showTaxReminder = calculatedTaxByGrossAmount !== undefined && displayedGrossAmount !== undefined
		&& !Object.hasOwn(calculatedTaxByGrossAmount, displayedGrossAmount);
	const paymentSummary = grossAmount !== undefined && displayedNetAmount !== undefined && paymentCurrency
		? [
			{ label: "dividend_payment_form_gross_amount", amount: grossAmount },
			{ label: "entity_dividend_payment_tax", amount: tax },
			{ label: "dividend_payment_form_net_amount", amount: displayedNetAmount },
		] as const
		: undefined;

	const brokerAccountId = brokerAccountField.value?.id;
	const [dividendAvailabilityRequest, setDividendAvailabilityRequest] = useState({ brokerAccountId });
	const [dividendAvailabilityResult, setDividendAvailabilityResult] = useState<{ request: typeof dividendAvailabilityRequest; availableDividends: AvailableDividendEntity[] | null }>();
	if (dividendAvailabilityRequest.brokerAccountId !== brokerAccountId) setDividendAvailabilityRequest({ brokerAccountId });

	const editedPayment = "dividendPayment" in context ? context.dividendPayment : null;
	const brokerAccountOptions = brokerAccounts ?? (editedPayment ? [editedPayment.brokerAccount] : []);
	const savedDividend = editedPayment && editedPayment.brokerAccount.id === brokerAccountId ? editedPayment.dividend : null;
	const accountDividendResult = dividendAvailabilityResult?.request === dividendAvailabilityRequest ? dividendAvailabilityResult : undefined;

	const dividends = useMemo(() => {
		const accountDividends = accountDividendResult?.availableDividends?.map(availableDividend => availableDividend.dividend) ?? [];
		return savedDividend && !findEntityById(accountDividends, savedDividend.id) ? [...accountDividends, savedDividend] : accountDividends;
	}, [accountDividendResult, savedDividend]);

	const availableSecurities = useMemo(() => {
		const securities = new Map<string, SecurityEntity>();
		dividends.forEach((dividendItem) => {
			const securityId = dividendItem.security.id;
			if (securities.has(securityId)) {
				return;
			}

			securities.set(securityId, dividendItem.security);
		});
		
		return [...securities.values()];
	}, [dividends]);
	const dividendsBySecurity = useMemo(() => {
		return dividends
			.filter((dividendItem) => dividendItem.security.id === selectedSecurity?.id)
			.sort((firstDividend, secondDividend) => secondDividend.snapshotDate.getTime() - firstDividend.snapshotDate.getTime());
	}, [selectedSecurity, dividends]);
	const availableDividendsById = useMemo(() => new Map(
		accountDividendResult?.availableDividends?.map((availableDividend) => [availableDividend.dividend.id, availableDividend])
	), [accountDividendResult]);
	const selectedAvailableDividend = dividend && availableDividendsById.get(dividend.id);
	const selectedQuantityAtSnapshot = !editedPayment && selectedAvailableDividend
		&& selectedAvailableDividend.dividend.security.id === selectedSecurity?.id
		? selectedAvailableDividend.quantityAtSnapshot
		: undefined;
	const taxablePayment = brokerAccountId && dividend && findEntityById(dividendsBySecurity, dividend.id)
		&& paymentCurrency && Number.isFinite(securitiesQuantity)
		&& grossAmount !== undefined && Number.isFinite(grossAmount) && grossAmount > 0
		? { grossAmount, currency: paymentCurrency } : undefined;
	const applyCalculatedTax = (calculatedTax: number) => {
		if (!taxablePayment || displayedGrossAmount === undefined) return;
		setValue("tax", calculatedTax, { shouldDirty: true, shouldValidate: isSubmitted });
		setCalculatedTaxByGrossAmount({ [displayedGrossAmount]: calculatedTax });
	};

	const getDividendOptionLabel = (dividendItem: DividendEntity) => {
		const date = formatDate(dividendItem.snapshotDate, i18n, true, "UTC");
		const amount = formatMoneyByCurrencyCulture(dividendItem.amount, dividendItem.security.currency.name);
		const availableDividend = availableDividendsById.get(dividendItem.id);
		return availableDividend
			? t("dividend_payment_form_available_option", { date, amount, quantity: availableDividend.quantityAtSnapshot.toLocaleString(i18n.language) })
			: t("dividend_payment_form_saved_option", { date, amount });
	};

	const changeSecuritiesQuantity = (quantity: number) => {
		setValue("securitiesQuantity", quantity, { shouldDirty: true, shouldValidate: isSubmitted });
	};

	const clearDividend = () => {
		changeDividend(null);
		if (!editedPayment) changeSecuritiesQuantity(0);
	};

	const onBrokerAccountSelected = (account: BrokerAccountEntity | null) => {
		if (account?.id === brokerAccountId) return;
		brokerAccountField.onChange(account);
		setSelectedSecurity(null);
		clearDividend();
	};

	const onSecuritySelected = (security: SecurityEntity | null) => {
		if (security?.id === selectedSecurity?.id) return;
		setSelectedSecurity(security);
		clearDividend();
	};

	const onDividendSelected = (dividendOption: DividendEntity | null) => {
		if (!dividendOption) {
			clearDividend();
			return;
		}
		if (dividendOption.id === dividend?.id) return;

		if (editedPayment) {
			const nextDividend = findEntityById(dividendsBySecurity, dividendOption.id);
			if (nextDividend) changeDividend(nextDividend);
			return;
		}

		const availableDividend = availableDividendsById.get(dividendOption.id);
		if (!availableDividend || availableDividend.dividend.security.id !== selectedSecurity?.id) return;

		changeDividend(availableDividend.dividend);
		changeSecuritiesQuantity(availableDividend.quantityAtSnapshot);
	};

	useEffect(() => {
		let isMounted = true;

		const loadData = async () => {
			try {
				const accounts = await getBrokerAccounts();
				if (isMounted) setBrokerAccounts(accounts);
			} catch {
				if (isMounted) setBrokerAccounts(null);
			}
		};

		if (isGlobalBrokerAccount) loadData();

		return () => {
			isMounted = false;
		};
	}, [isGlobalBrokerAccount]);

	useEffect(() => {
		const { brokerAccountId } = dividendAvailabilityRequest;
		if (!brokerAccountId) return;
		let isCurrent = true;
		getAvailableDividends(brokerAccountId).catch(() => null).then((availableDividends) => {
			if (isCurrent) setDividendAvailabilityResult({ request: dividendAvailabilityRequest, availableDividends });
		});
		return () => { isCurrent = false; };
	}, [dividendAvailabilityRequest]);

	useEffect(() => {
		reset(getFormDefaultValues());
	}, [reset, getFormDefaultValues, context]);

	const onSubmit = (dividendPayment: DividendPaymentFormInput) => {
		onSaved(dividendPayment as DividendPaymentEntity);
		modalRef.current?.closeModal();
	};

	const handleFormSubmit: React.FormEventHandler = (event) => {
		handleSubmit(onSubmit)(event);
	};

	const getDividendAvailabilityMessageKey = () => {
		if (!brokerAccountId) return isGlobalBrokerAccount ? "dividend_payment_form_select_account" : undefined;
		if (!accountDividendResult) return "dividend_payment_form_dividends_loading";
		if (accountDividendResult.availableDividends === null) return "dividend_payment_form_dividends_error";
		if (accountDividendResult.availableDividends.length === 0) {
			return savedDividend ? "dividend_payment_form_dividends_no_alternatives" : "dividend_payment_form_dividends_empty";
		}
	};
	const dividendAvailabilityMessageKey = getDividendAvailabilityMessageKey();

	return (
		<BaseFormModal ref={modalRef} title={t("entity_dividend_payment_form_title")} 
			visibilityChanged={(open) => {
				if (open) return;
				reset(getFormDefaultValues());
				setSelectedSecurity(initialSecurity);
				setCalculatedTaxByGrossAmount(undefined);
			}}
			submitHandler={handleFormSubmit}>
			{
				isGlobalBrokerAccount &&
				<Field.Root mt={4} invalid={!!errors.brokerAccount}>
					<Field.Label>{t("entity_dividend_payment_broker_account")}</Field.Label>
					<BaseSelect<BrokerAccountEntity, true> placeholder={t("entity_security_transaction_broker_account_placeholder")}
						selectedValue={brokerAccountId} onSelected={onBrokerAccountSelected} isClearable
						collection={brokerAccountOptions}
						labelSelector={account => account.name}
						valueSelector={account => account.id}
						isDisabled={!brokerAccounts} />
					<Field.ErrorText>{errors.brokerAccount?.message}</Field.ErrorText>
				</Field.Root>
			}
			<Text role="status" mt={dividendAvailabilityMessageKey ? 3 : 0} fontSize="sm" color="text_secondary">
				{dividendAvailabilityMessageKey && t(dividendAvailabilityMessageKey)}
			</Text>
			{dividendAvailabilityMessageKey === "dividend_payment_form_dividends_error" && (
				<Button type="button" size="sm" variant="outline" mt={2} onClick={() => setDividendAvailabilityRequest({ brokerAccountId })}>
					{t("dividend_payment_form_dividends_retry")}
				</Button>
			)}
			<Field.Root mt={4}>
				<Field.Label>{t("dividend_payment_form_security")}</Field.Label>
				<BaseSelect<SecurityEntity>
					selectedValue={selectedSecurity}
					onSelected={onSecuritySelected}
					labelSelector={(security) => `${security.name} (${security.ticker})`}
					valueSelector={(security) => security.id}
					collection={availableSecurities}
					isDisabled={availableSecurities.length === 0}
				/>
			</Field.Root>
			<Field.Root mt={4} invalid={!!errors.dividend}>
				<Field.Label>{t("entity_dividend_payment_dividend")}</Field.Label>
				<BaseSelect<DividendEntity, true> isClearable placeholder="Select security"
					selectedValue={dividend?.id} onSelected={onDividendSelected}
					collection={dividendsBySecurity} 
					labelSelector={getDividendOptionLabel}
					valueSelector={(dividendItem => dividendItem.id)}
					isDisabled={dividendsBySecurity.length === 0}/>
				<Field.ErrorText>{errors.dividend?.message}</Field.ErrorText>
			</Field.Root>
			<Field.Root mt={4} invalid={!!errors.securitiesQuantity}>
				<Field.Label>{t("entity_dividend_payment_securities_quantity")}</Field.Label>
				<MoneyInput name="securitiesQuantity" control={control} currency="шт." decimalScale={0} showWordsHelper={false} placeholder='100' />
				{selectedQuantityAtSnapshot !== undefined && (
					<Field.HelperText>{t("dividend_payment_form_quantity_source")}</Field.HelperText>
				)}
				{selectedQuantityAtSnapshot !== undefined && securitiesQuantity !== selectedQuantityAtSnapshot && (
					<Button type="button" size="sm" variant="outline" onClick={() => changeSecuritiesQuantity(selectedQuantityAtSnapshot)}>
						{t("dividend_payment_form_restore_quantity")}
					</Button>
				)}
				<Field.ErrorText>{errors.securitiesQuantity?.message}</Field.ErrorText>
			</Field.Root>
			<Field.Root mt={4} invalid={!!errors.tax}>
				<Flex justify="space-between" align="center" wrap="wrap" gap={2} w="100%">
					<Field.Label>{t("entity_dividend_payment_tax")}</Field.Label>
					<Dialog.Context>
						{({ open }) => open && <DividendTaxCalculator payment={taxablePayment} onApply={applyCalculatedTax} />}
					</Dialog.Context>
				</Flex>
				<MoneyInput name="tax" control={control} currency={selectedSecurity?.currency.name ?? ''} placeholder='0'
					onNumberValueChange={() => setCalculatedTaxByGrossAmount(undefined)} />
				{showTaxReminder && <Field.HelperText>{t("dividend_payment_form_tax_reminder")}</Field.HelperText>}
				<Field.ErrorText>{errors.tax?.message}</Field.ErrorText>
			</Field.Root>
			<Field.Root mt={4} invalid={!!errors.receivedAt}>
				<Field.Label>{t("entity_dividend_received_at")}</Field.Label>
				<DateSelect name="receivedAt" control={control}/>
				<Field.ErrorText>{errors.receivedAt?.message}</Field.ErrorText>
			</Field.Root>
			{paymentSummary && (
				<Stack as="dl" mt={4} gap={1} fontSize="sm">
					{paymentSummary.map(({ label, amount }) => (
						<Flex key={label} justify="space-between" gap={3} wrap="wrap">
							<Text as="dt">{t(label)}</Text>
							<Text as="dd">{formatMoneyByCurrencyCulture(amount, paymentCurrency)}</Text>
						</Flex>
					))}
				</Stack>
			)}
		</BaseFormModal>
	);
};

export default DividendPaymentModal;

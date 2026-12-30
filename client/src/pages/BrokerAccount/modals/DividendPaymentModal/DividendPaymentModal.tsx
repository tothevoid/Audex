import { Field, Input } from "@chakra-ui/react";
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

	const [brokerAccounts, setBrokerAccounts] = useState<BrokerAccountEntity[]>([]);
	const [dividendAvailabilityResult, setDividendAvailabilityResult] = useState<{ brokerAccountId: string; availableDividends: AvailableDividendEntity[] }>();
	const [isLoading, setIsLoading] = useState<boolean>(true);

	const initialSecurity = useMemo(() => {
		return "dividendPayment" in context ? (context.dividendPayment?.dividend?.security ?? null) : null;
	}, [context]);
	const [selectedSecurity, setSelectedSecurity] = useState<SecurityEntity | null>(initialSecurity);

	const [previousContext, setPreviousContext] = useState(context);
	if (context !== previousContext) {
		setPreviousContext(context);
		setSelectedSecurity(initialSecurity);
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

	const payment = (securitiesQuantity && dividend) ? (securitiesQuantity * dividend.amount - tax) : 0;

	const brokerAccountId = brokerAccountField.value?.id;
	const editedPayment = "dividendPayment" in context ? context.dividendPayment : null;
	const savedDividend = editedPayment && editedPayment.brokerAccount.id === brokerAccountId ? editedPayment.dividend : null;
	const accountDividendResult = dividendAvailabilityResult?.brokerAccountId === brokerAccountId ? dividendAvailabilityResult : undefined;
	const dividends = useMemo(() => {
		const accountDividends = accountDividendResult?.availableDividends.map(availableDividend => availableDividend.dividend) ?? [];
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
	const dividendsBySecurity = useMemo(() => dividends.filter((item) => item.security.id === selectedSecurity?.id), [selectedSecurity, dividends]);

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

		const availableDividend = accountDividendResult?.availableDividends.find(({ dividend: accountDividend }) =>
			accountDividend.id === dividendOption.id && accountDividend.security.id === selectedSecurity?.id
		);
		if (!availableDividend) return;

		changeDividend(availableDividend.dividend);
		changeSecuritiesQuantity(availableDividend.quantityAtSnapshot);
	};

	const fetchBrokerAccounts = useCallback(async () => {
		if (!isGlobalBrokerAccount) {
			return;
		}

		const accounts = await getBrokerAccounts();
		setBrokerAccounts(accounts);
	}, [isGlobalBrokerAccount]);

	useEffect(() => {
		let isMounted = true;

		const loadData = async () => {
			try {
				await Promise.all([
					fetchBrokerAccounts(),
					brokerAccountId && getAvailableDividends(brokerAccountId).then((availableDividends) => {
						if (isMounted) {
							setDividendAvailabilityResult({ brokerAccountId, availableDividends });
						}
					})
				]);
			} finally {
				if (isMounted) {
					setIsLoading(false);
				}
			}
		};

		loadData();

		return () => {
			isMounted = false;
		};
	}, [fetchBrokerAccounts, brokerAccountId]);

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

	return (
		<BaseFormModal ref={modalRef} title={t("entity_dividend_payment_form_title")} 
			visibilityChanged={(open) => {
				if (open) return;
				reset(getFormDefaultValues());
				setSelectedSecurity(initialSecurity);
			}}
			submitHandler={handleFormSubmit}>
			{
				isGlobalBrokerAccount &&
				<Field.Root mt={4} invalid={!!errors.brokerAccount}>
					<Field.Label>{t("entity_dividend_payment_broker_account")}</Field.Label>
					<BaseSelect<BrokerAccountEntity, true> placeholder={t("entity_security_transaction_broker_account_placeholder")}
						selectedValue={brokerAccountId} onSelected={onBrokerAccountSelected} isClearable
						collection={brokerAccounts} 
						labelSelector={account => account.name}
						valueSelector={account => account.id}
						isDisabled={isLoading} />
					<Field.ErrorText>{errors.brokerAccount?.message}</Field.ErrorText>
				</Field.Root>
			}
			<Field.Root mt={4}>
				<Field.Label>{t("dividend_payment_form_security")}</Field.Label>
				<BaseSelect<SecurityEntity>
					selectedValue={selectedSecurity}
					onSelected={onSecuritySelected}
					labelSelector={(security) => `${security.name} (${security.ticker})`}
					valueSelector={(security) => security.id}
					collection={availableSecurities}
					isDisabled={isLoading || availableSecurities.length === 0}
				/>
			</Field.Root>
			<Field.Root mt={4} invalid={!!errors.dividend}>
				<Field.Label>{t("entity_dividend_payment_dividend")}</Field.Label>
				<BaseSelect<DividendEntity, true> isClearable placeholder="Select security"
					selectedValue={dividend?.id} onSelected={onDividendSelected}
					collection={dividendsBySecurity} 
					labelSelector={(dividendItem: DividendEntity) => 
						`${formatDate(dividendItem.snapshotDate, i18n)} (${formatMoneyByCurrencyCulture(dividendItem.amount, dividendItem.security.currency.name)})`} 
					valueSelector={(dividendItem => dividendItem.id)}
					isDisabled={isLoading || !selectedSecurity || dividendsBySecurity.length === 0}/>
				<Field.ErrorText>{errors.dividend?.message}</Field.ErrorText>
			</Field.Root>
			<Field.Root mt={4} invalid={!!errors.securitiesQuantity}>
				<Field.Label>{t("entity_dividend_payment_securities_quantity")}</Field.Label>
				<MoneyInput name="securitiesQuantity" control={control} currency="шт." decimalScale={0} showWordsHelper={false} placeholder='100' />
				<Field.ErrorText>{errors.securitiesQuantity?.message}</Field.ErrorText>
			</Field.Root>
			<Field.Root mt={4} invalid={!!errors.tax}>
				<Field.Label>{t("entity_dividend_payment_tax")}</Field.Label>
				<MoneyInput name="tax" control={control} currency={selectedSecurity?.currency.name ?? ''} placeholder='0' />
				<Field.ErrorText>{errors.tax?.message}</Field.ErrorText>
			</Field.Root>
			<Field.Root mt={4} invalid={!!errors.receivedAt}>
				<Field.Label>{t("entity_dividend_received_at")}</Field.Label>
				<DateSelect name="receivedAt" control={control}/>
				<Field.ErrorText>{errors.receivedAt?.message}</Field.ErrorText>
			</Field.Root>
			{
				payment > 0 && <Field.Root mt={4}>
					<Field.Label>{t("dividend_payment_form_payment")}</Field.Label>
					<Input disabled value={selectedSecurity ? formatMoneyByCurrencyCulture(payment, selectedSecurity?.currency.name): ""}/>
				</Field.Root>
			}
		</BaseFormModal>
	);
};

export default DividendPaymentModal;

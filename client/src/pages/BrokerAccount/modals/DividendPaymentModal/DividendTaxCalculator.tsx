import { Button, Field, Popover, Stack } from "@chakra-ui/react";
import { useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { ControlledMoneyInput } from "@/shared/components/MoneyInput/MoneyInput";
import { ModalCancelButton, ModalConfirmButton, ModalFooterActions } from "@/shared/modals/components/ModalButtons";
import { formatMoneyByCurrencyCulture } from "@/shared/utilities/formatters/moneyFormatter";

interface DividendTaxCalculatorProps {
	payment: { grossAmount: number; currency: string } | undefined;
	onApply: (tax: number) => void;
}

const calculateDividendTax = (grossAmount: number, rate: number) => {
	const amount = grossAmount * (rate / 100);
	const cents = amount * 100;
	// Account for floating-point residue at a half-cent boundary.
	return cents < Number.MAX_SAFE_INTEGER ? Math.round(cents + Number.EPSILON * cents) / 100 : Number(amount.toFixed(2));
};

export default function DividendTaxCalculator({ payment, onApply }: DividendTaxCalculatorProps) {
	const { t, i18n } = useTranslation();
	const triggerRef = useRef<HTMLButtonElement>(null);
	const [isOpen, setIsOpen] = useState(false);
	const [rate, setRate] = useState<number | "">("");
	const isRateValid = rate !== "" && Number.isFinite(rate) && rate >= 0 && rate <= 100;
	const calculation = payment && isRateValid ? { ...payment, rate, tax: calculateDividendTax(payment.grossAmount, rate) } : undefined;
	const preview = calculation && t("dividend_payment_form_tax_preview", {
		gross: formatMoneyByCurrencyCulture(calculation.grossAmount, calculation.currency),
		rate: calculation.rate.toLocaleString(i18n.language, { maximumFractionDigits: 4 }),
		tax: formatMoneyByCurrencyCulture(calculation.tax, calculation.currency),
	});
	const close = () => {
		setIsOpen(false);
		setRate("");
	};
	const closeAndRestoreFocus = () => {
		triggerRef.current?.focus({ preventScroll: true });
		close();
	};
	const apply = () => {
		if (!calculation) return;
		onApply(calculation.tax);
		closeAndRestoreFocus();
	};

	return (
		<Popover.Root open={isOpen} portalled={false} onOpenChange={({ open }) => open ? setIsOpen(true) : close()}
			positioning={{ placement: "bottom-end", strategy: "fixed", gutter: 6 }}>
			<Popover.Trigger asChild>
				<Button ref={triggerRef} type="button" size="sm" variant="outline" disabled={!payment}>{t("dividend_payment_form_tax_calculate")}</Button>
			</Popover.Trigger>
			<Popover.Positioner>
				<Popover.Content w="min(20rem, var(--available-width, calc(100vw - 48px)))" overflowY="auto"
					aria-label={t("dividend_payment_form_tax_calculate")}>
					<Popover.Body as={Stack} gap={3}>
						<Field.Root invalid={rate !== "" && !isRateValid}>
							<Field.Label>{t("dividend_payment_form_tax_rate")}</Field.Label>
							<ControlledMoneyInput value={rate} onValueChange={setRate} currency="%" placeholder="" decimalScale={4}
								allowEmpty allowNegative showWordsHelper={false} onKeyDown={(event) => {
									if (event.key === "Enter") event.preventDefault();
								}} />
							{preview && <Field.HelperText overflowWrap="anywhere">{preview}</Field.HelperText>}
						</Field.Root>
						<ModalFooterActions wrap="wrap" gap={2}>
							<ModalCancelButton type="button" size="sm" onClick={closeAndRestoreFocus} />
							<ModalConfirmButton type="button" size="sm" disabled={!calculation} onClick={apply}>
								{t("currency_transaction_apply_rate")}
							</ModalConfirmButton>
						</ModalFooterActions>
					</Popover.Body>
				</Popover.Content>
			</Popover.Positioner>
		</Popover.Root>
	);
}

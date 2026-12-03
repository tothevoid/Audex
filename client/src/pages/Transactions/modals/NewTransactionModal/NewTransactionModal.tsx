import React, { RefObject, useCallback, useMemo, useState } from 'react';
import { Box } from '@chakra-ui/react';
import { useTranslation } from 'react-i18next';
import BaseFormModal from '@/shared/modals/BaseFormModal/BaseFormModal';
import ButtonGroup, { ButtonGroupOption } from '@/shared/components/ButtonGroup/ButtonGroup';
import { BaseModalRef } from '@/shared/utilities/modalUtilities';
import CurrencyTransactionForm from '@/pages/Transactions/components/CurrencyTransactionForm/CurrencyTransactionForm';
import TransactionForm from '@/pages/Transactions/components/TransactionForm/TransactionForm';
import { TransactionEntity } from '@/models/transactions/TransactionEntity';
import { CurrencyTransactionEntity } from '@/models/transactions/CurrencyTransactionEntity';
import { MdCurrencyExchange } from 'react-icons/md';
import { GrTransaction } from 'react-icons/gr';
import { FieldValues, UseFormHandleSubmit } from 'react-hook-form';

export type SetSubmitHandler = <T extends FieldValues>(submit: UseFormHandleSubmit<T>, handler: (data: T) => Promise<void>) => void;

interface ModalProps {
    modalRef: RefObject<BaseModalRef | null>
    onTransactionSaved: (transaction: TransactionEntity) => Promise<void>
    onCurrencyTransactionSaved: (currencyTransaction: CurrencyTransactionEntity) => Promise<void>
}

type NewTransactionTab = "base" | "currency";

interface State {
    activeFormHandler?: React.FormEventHandler
}

const NewTransactionModal: React.FC<ModalProps> = ({
    modalRef,
    onTransactionSaved,
    onCurrencyTransactionSaved,
}: ModalProps) => {
    const { t } = useTranslation();

    const [activeTab, setActiveTab] = useState<NewTransactionTab>("base");
    const [state, setState] = useState<State>({});

    const setSubmitHandler: SetSubmitHandler = useCallback(<T extends FieldValues>(submit: UseFormHandleSubmit<T>, handler: (data: T) => Promise<void>) => {
        const wrappedHandler = async (data: T) => {
            await handler(data);
            modalRef?.current?.closeModal();
        };

        setState((currentState) => {
            return { ...currentState, activeFormHandler: submit(wrappedHandler) };
        });
    }, [modalRef]);

    const onSubmit = async (event: React.FormEvent) => {
        if (!state.activeFormHandler) {
            return;
        }

        await state.activeFormHandler(event);
    };

    const tabOptions = useMemo<ButtonGroupOption<NewTransactionTab>[]>(() => [
        {
            value: "base",
            label: t("new_transaction_account_transaction_title"),
            icon: <GrTransaction />,
        },
        {
            value: "currency",
            label: t("new_transaction_account_currency_title"),
            icon: <MdCurrencyExchange />,
        },
    ], [t]);

    const headerButtons = (
        <Box ml={{ base: 0, sm: "auto" }}>
            <ButtonGroup<NewTransactionTab>
                size="xs"
                options={tabOptions}
                value={activeTab}
                onChange={setActiveTab}
            />
        </Box>
    );

    return (
        <BaseFormModal
            ref={modalRef}
            size="xl"
            title={t("new_transaction_form_title")}
            headerExtra={headerButtons}
            submitHandler={onSubmit}
            visibilityChanged={(open) => {
                if (!open) {
                    setActiveTab("base");
                }
            }}
        >
            {activeTab === "base" ? (
                <TransactionForm setSubmitHandler={setSubmitHandler} onTransactionSaved={onTransactionSaved} />
            ) : (
                <CurrencyTransactionForm setSubmitHandler={setSubmitHandler} onCurrencyTransactionSaved={onCurrencyTransactionSaved} />
            )}
        </BaseFormModal>
    );
};

export default NewTransactionModal;
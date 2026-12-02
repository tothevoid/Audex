import React, { RefObject, useCallback, useState } from 'react';
import { useTranslation } from 'react-i18next';
import BaseFormModal from '@/shared/modals/BaseFormModal/BaseFormModal';
import { BaseModalRef } from '@/shared/utilities/modalUtilities';
import CurrencyTransactionForm from '@/pages/Transactions/components/CurrencyTransactionForm/CurrencyTransactionForm';
import { CurrencyTransactionEntity } from '@/models/transactions/CurrencyTransactionEntity';
import { AccountEntity } from '@/models/accounts/AccountEntity';
import { FieldValues, UseFormHandleSubmit } from 'react-hook-form';
import { SetSubmitHandler } from '@/pages/Transactions/modals/NewTransactionModal/NewTransactionModal';

interface ModalProps {
    modalRef: RefObject<BaseModalRef | null>,
    currencyTransaction?: CurrencyTransactionEntity | null,
    currentAccount?: AccountEntity | null,
    onSaved: (transaction: CurrencyTransactionEntity) => Promise<void>
}

interface State {
    formHandler?: React.FormEventHandler
}

const CurrencyTransactionModal: React.FC<ModalProps> = ({
    modalRef,
    currencyTransaction,
    currentAccount,
    onSaved,
}: ModalProps) => {
    const { t } = useTranslation();

    const [state, setState] = useState<State>({});

    const setSubmitHandler: SetSubmitHandler = useCallback(<T extends FieldValues>(submit: UseFormHandleSubmit<T>, handler: (data: T) => Promise<void>) => {
        const wrappedHandler = async (data: T) => {
            await handler(data);
            modalRef?.current?.closeModal();
        };

        setState((currentState) => {
            return { ...currentState, formHandler: submit(wrappedHandler) };
        });
    }, [modalRef]);
    
    const onSubmit = (event: React.FormEvent) => {
        if (!state.formHandler) {
            return;
        }

        state.formHandler(event);
    };

    return <BaseFormModal ref={modalRef} size="xl" title={t("currency_transaction_modal_title")} submitHandler={onSubmit}>
        <CurrencyTransactionForm currencyTransaction={currencyTransaction} currentAccount={currentAccount} setSubmitHandler={setSubmitHandler} onCurrencyTransactionSaved={onSaved} />
    </BaseFormModal>;
};

export default CurrencyTransactionModal;
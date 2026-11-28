import { Field, HStack, Icon, Portal, Tooltip } from "@chakra-ui/react";
import { forwardRef, useEffect, useImperativeHandle, useMemo, useRef, useState } from "react";
import { MdInfoOutline } from "react-icons/md";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { useTranslation } from "react-i18next";
import BaseFormModal from "@/shared/modals/BaseFormModal/BaseFormModal";
import { BaseModalRef } from "@/shared/utilities/modalUtilities";
import CollectionSelect from "@/shared/components/CollectionSelect/CollectionSelect";
import { useCurrencies } from "@/shared/hooks/queries/useCurrencies";
import { getAppSettingsAsync, updateAppSettingsAsync } from "@/api/common/appSettingsApi";
import { AppSettingsEntity } from "@/models/common/AppSettingsEntity";
import { CurrencyEntity } from "@/models/currencies/CurrencyEntity";
import { findEntityById } from "@/shared/utilities/arrayUtilities";
import { Nullable } from "@/shared/utilities/nullable";
import { notify } from "@/shared/components/Toaster";
import { AppSettingsFormInput, getAppSettingsValidationSchema } from "./AppSettingsValidationSchema";

const getFormDefaultValues = (
    appSettings: Nullable<AppSettingsEntity>,
    currencies: CurrencyEntity[]
): Partial<AppSettingsFormInput> => ({
    id: appSettings?.id ?? "",
    currencySyncBaseCurrency: appSettings?.currencySyncBaseCurrencyId
        ? findEntityById(
            currencies,
            appSettings.currencySyncBaseCurrencyId,
            appSettings.currencySyncBaseCurrency ?? undefined
        )
        : undefined,
});

const AppSettingsModal = forwardRef<BaseModalRef>((_, ref) => {
    const { t } = useTranslation();
    const modalRef = useRef<BaseModalRef>(null);
    const { data: currencies = [] } = useCurrencies();
    const [appSettings, setAppSettings] = useState<Nullable<AppSettingsEntity>>(null);

    useImperativeHandle(ref, () => ({
        openModal: () => modalRef.current?.openModal(),
        closeModal: () => modalRef.current?.closeModal(),
    }));

    const validationSchema = useMemo(() => getAppSettingsValidationSchema(t), [t]);

    const { handleSubmit, control, formState: { errors }, reset } = useForm<AppSettingsFormInput>({
        resolver: zodResolver(validationSchema),
        mode: "onBlur",
        defaultValues: getFormDefaultValues(appSettings, currencies),
    });

    useEffect(() => {
        if (appSettings) {
            reset(getFormDefaultValues(appSettings, currencies));
        }
    }, [appSettings, currencies, reset]);

    const onVisibilityChanged = async (isOpen: boolean) => {
        if (!isOpen) {
            return;
        }

        const loadedSettings = await getAppSettingsAsync();
        if (loadedSettings) {
            setAppSettings(loadedSettings);
            reset(getFormDefaultValues(loadedSettings, currencies));
        }
    };

    const onSubmit = async (formData: AppSettingsFormInput) => {
        const selectedCurrency = findEntityById(currencies, formData.currencySyncBaseCurrency.id)
            ?? appSettings?.currencySyncBaseCurrency;

        if (!selectedCurrency) {
            return;
        }

        const updatedSettings: AppSettingsEntity = {
            id: formData.id,
            currencySyncBaseCurrencyId: selectedCurrency.id,
            currencySyncBaseCurrency: selectedCurrency,
        };

        const result = await updateAppSettingsAsync(updatedSettings);

        if (!result.isSuccess) {
            notify.error(t("toast_error_title"), result.errorMessage);
            return;
        }

        setAppSettings(updatedSettings);
        notify.success(t("app_settings_saved_title"), t("app_settings_saved_desc"));
        modalRef.current?.closeModal();
    };

    return (
        <BaseFormModal
            ref={modalRef}
            title={t("app_settings_modal_title")}
            submitHandler={handleSubmit(onSubmit)}
            visibilityChanged={onVisibilityChanged}
            saveButtonTitle={t("modals_save_button")}
            bodyOverflowY="visible"
        >
            <Field.Root invalid={!!errors.currencySyncBaseCurrency}>
                <Field.Label>
                    <HStack gap={1.5} align="center">
                        <span>{t("app_settings_currency_sync_base")}</span>
                        <Tooltip.Root positioning={{ placement: "top" }}>
                            <Tooltip.Trigger asChild>
                                <Icon color="text_secondary" cursor="help" boxSize={4}>
                                    <MdInfoOutline />
                                </Icon>
                            </Tooltip.Trigger>
                            <Portal>
                                <Tooltip.Positioner>
                                    <Tooltip.Content
                                        bg="background_primary"
                                        color="text_primary"
                                        borderColor="border_primary"
                                        borderWidth="1px"
                                        fontSize="xs"
                                        maxW="260px"
                                    >
                                        {t("app_settings_currency_sync_base_hint")}
                                    </Tooltip.Content>
                                </Tooltip.Positioner>
                            </Portal>
                        </Tooltip.Root>
                    </HStack>
                </Field.Label>
                <CollectionSelect
                    name="currencySyncBaseCurrency"
                    control={control}
                    placeholder={t("app_settings_currency_sync_base_placeholder")}
                    collection={currencies}
                    labelSelector={(currency) => currency.name}
                    valueSelector={(currency) => currency.id}
                    isOptionVisible={(currency) => currency.active}
                />
                <Field.ErrorText>{errors.currencySyncBaseCurrency?.message}</Field.ErrorText>
            </Field.Root>
        </BaseFormModal>
    );
});

AppSettingsModal.displayName = "AppSettingsModal";

export default AppSettingsModal;

import { TFunction } from "i18next";
import { z } from "zod";

export const getAppSettingsValidationSchema = (t: TFunction) => z.object({
    id: z.string(),
    currencySyncBaseCurrency: z.object({
        id: z.string().min(1, t("validation_currency_required")),
        name: z.string(),
    }, { message: t("validation_currency_required") }),
});

export type AppSettingsFormInput = z.infer<ReturnType<typeof getAppSettingsValidationSchema>>;

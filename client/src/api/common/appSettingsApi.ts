import { getEntity, updateEntityResult } from "@/api/basicApi";
import { AppSettingsEntity } from "@/models/common/AppSettingsEntity";
import { OperationResult } from "@/shared/models/OperationResult";

const baseUrl = "AppSettings";

export const getAppSettingsAsync = async (): Promise<AppSettingsEntity | void> => {
    return await getEntity<AppSettingsEntity>(baseUrl);
};

export const updateAppSettingsAsync = async (settings: AppSettingsEntity): Promise<OperationResult<boolean>> => {
    return await updateEntityResult<AppSettingsEntity, boolean>(baseUrl, settings);
};

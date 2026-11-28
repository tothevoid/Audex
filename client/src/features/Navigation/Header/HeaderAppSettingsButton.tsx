import React, { useRef } from "react";
import { useTranslation } from "react-i18next";
import { MdSettings } from "react-icons/md";
import { HeaderButton } from "./HeaderButton";
import AppSettingsModal from "@/features/AppSettingsModal/AppSettingsModal";
import { BaseModalRef } from "@/shared/utilities/modalUtilities";

export const HeaderAppSettingsButton: React.FC = () => {
    const { t } = useTranslation();
    const modalRef = useRef<BaseModalRef>(null);
    const title = t("app_settings_modal_title");

    const handleOpen = () => {
        modalRef.current?.openModal();
    };

    return (
        <>
            <HeaderButton
                aria-label={title}
                title={title}
                onClick={handleOpen}
                icon={<MdSettings />}
            />
            <AppSettingsModal ref={modalRef} />
        </>
    );
};

export default HeaderAppSettingsButton;

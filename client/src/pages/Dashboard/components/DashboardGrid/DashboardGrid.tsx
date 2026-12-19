import React from "react";
import { useTranslation } from "react-i18next";
import { ResponsiveGridLayout, useContainerWidth, EventCallback, Layout } from "react-grid-layout";
import "react-grid-layout/css/styles.css";
import "./DashboardGrid.scss";
import { MdDashboardCustomize } from "react-icons/md";
import { normalizeWidgetGrid, WidgetConfig } from "@/models/dashboard/WidgetEntity";
import Placeholder from "@/shared/components/Placeholder/Placeholder";
import AddButton from "@/shared/components/AddButton/AddButton";
import { WidgetContainer } from "../WidgetContainer/WidgetContainer";

interface DashboardGridProps {
    widgets: WidgetConfig[];
    dashboardId: string;
    isEditMode: boolean;
    onLayoutCommit: (layout: Layout) => void;
    onRemoveWidget: (widgetId: string) => void;
    onOpenSettings: (widget: WidgetConfig) => void;
    onOpenAddWidget: () => void;
}

export const DashboardGrid: React.FC<DashboardGridProps> = ({
    widgets,
    dashboardId,
    isEditMode,
    onLayoutCommit,
    onRemoveWidget,
    onOpenSettings,
    onOpenAddWidget
}) => {
    const { t } = useTranslation();
    const { width, mounted, containerRef: measuredRef } = useContainerWidth({ measureBeforeMount: true });

    const layouts = {
        lg: widgets.map(widget => {
            const grid = normalizeWidgetGrid(widget.grid);
            return {
                i: widget.id,
                x: grid.x,
                y: grid.y,
                w: grid.w,
                h: grid.h,
                minW: grid.minW,
                minH: grid.minH
            };
        })
    };

    const handleLayoutCommit: EventCallback = (layout, previousItem) => {
        if (!previousItem) return;

        const currentItem = layout.find((item) => item.i === previousItem.i);
        if (!currentItem) return;

        if (
            currentItem.x === previousItem.x &&
            currentItem.y === previousItem.y &&
            currentItem.w === previousItem.w &&
            currentItem.h === previousItem.h
        ) {
            return;
        }

        onLayoutCommit(layout);
    };

    return (
        <div ref={measuredRef} style={{ width: "100%", minHeight: "450px", contain: "inline-size" }}>
            {widgets.length === 0 ? (
                <Placeholder
                    text={t("dashboard_no_widgets")}
                    icon={<MdDashboardCustomize />}
                >
                    <AddButton
                        buttonTitle={t("dashboard_add_widget")}
                        onClick={onOpenAddWidget}
                    />
                </Placeholder>
            ) : mounted && width > 0 ? (
                <ResponsiveGridLayout
                    width={width}
                    className="layout"
                    layouts={layouts}
                    breakpoints={{ lg: 1200, md: 996, sm: 768, xs: 480, xxs: 0 }}
                    cols={{ lg: 12, md: 10, sm: 6, xs: 4, xxs: 2 }}
                    rowHeight={85}
                    dragConfig={{
                        enabled: isEditMode,
                        handle: ".widget-drag-handle"
                    }}
                    resizeConfig={{
                        enabled: isEditMode
                    }}
                    onDragStop={handleLayoutCommit}
                    onResizeStop={handleLayoutCommit}
                    margin={[16, 16]}
                    containerPadding={[0, 0]}
                >
                    {widgets.map(widget => (
                        <WidgetContainer
                            key={widget.id}
                            widget={widget}
                            dashboardId={dashboardId}
                            isEditMode={isEditMode}
                            onRemoveWidget={onRemoveWidget}
                            onOpenSettings={onOpenSettings}
                        />
                    ))}
                </ResponsiveGridLayout>
            ) : null}
        </div>
    );
};

import {
    Box,
    Combobox,
    createListCollection,
    HStack,
    Portal,
    useFilter,
} from "@chakra-ui/react";
import { ReactNode, useMemo, useRef, useState } from "react";
import { useTranslation } from "react-i18next";

const DEFAULT_MAX_VISIBLE_ROWS = 7;
const MIN_VISIBLE_ROWS = 4;
const OPTION_ROW_HEIGHT = 36;
const MENU_VERTICAL_PADDING = 8;
const VIEWPORT_OVERFLOW_PADDING = 8;
const MAX_MENU_WIDTH_GROWTH = 120;
const MAX_EXPANDED_MENU_WIDTH = 360;

const MENU_ANCHOR_WIDTH = "var(--reference-width, 0px)";
const MENU_AVAILABLE_WIDTH = `var(--available-width, calc(100vw - ${2 * VIEWPORT_OVERFLOW_PADDING}px))`;
const MENU_GROWTH_LIMIT = `min(calc(${MENU_ANCHOR_WIDTH} + ${MAX_MENU_WIDTH_GROWTH}px), ${MAX_EXPANDED_MENU_WIDTH}px)`;
const menuWidthStyles = {
    width: "max-content",
    // Override the positioner's inline minimum when sameWidth is disabled.
    minWidth: `min(${MENU_AVAILABLE_WIDTH}, ${MENU_ANCHOR_WIDTH})`,
    maxWidth: `min(${MENU_AVAILABLE_WIDTH}, max(${MENU_ANCHOR_WIDTH}, ${MENU_GROWTH_LIMIT}))`,
};

export type ValueType<T, IsClearable extends boolean> = IsClearable extends true ? T | null : T;

export interface BaseSelectProps<T, IsClearable extends boolean = false> {
    ariaLabel?: string;
    defaultOpen?: boolean;
    placeholder?: string;
    collection: readonly T[] | T[];
    selectedValue?: T | string | number | null | undefined;
    labelSelector: (item: T) => string;
    valueSelector: (item: T) => string | number;
    iconSelector?: (item: T) => ReactNode;
    onSelected: (item: ValueType<T, IsClearable>) => void;
    isDisabled?: boolean;
    isOptionVisible?: (item: T) => boolean;
    isClearable?: IsClearable;
    isSearchable?: boolean;
    maxRows?: number;
    size?: "sm" | "md" | "lg";
    menuPlacement?: "auto" | "bottom" | "top";
}

interface ComboboxOption<T> {
    item: T;
    label: string;
    value: string;
}

const BaseSelect = <T, IsClearable extends boolean = false>({
    ariaLabel,
    defaultOpen = false,
    placeholder,
    selectedValue,
    onSelected,
    collection = [],
    labelSelector,
    valueSelector,
    iconSelector,
    isDisabled = false,
    isOptionVisible,
    isClearable = false as IsClearable,
    isSearchable = true,
    maxRows = DEFAULT_MAX_VISIBLE_ROWS,
    size = "md",
    menuPlacement = "auto",
}: BaseSelectProps<T, IsClearable>) => {
    const { t } = useTranslation();
    const { contains } = useFilter({ sensitivity: "base" });
    const [isOpen, setIsOpen] = useState(defaultOpen && !isDisabled);
    const [searchQuery, setSearchQuery] = useState("");
    const [autoFlip, setAutoFlip] = useState(true);
    const controlRef = useRef<HTMLDivElement | null>(null);

    const selectedItem = useMemo(() => {
        if (selectedValue === null || selectedValue === undefined || selectedValue === "") {
            return null;
        }

        const targetValue =
            typeof selectedValue === "object"
                ? String(valueSelector(selectedValue as T))
                : String(selectedValue);

        return collection.find((item) => String(valueSelector(item)) === targetValue) ?? null;
    }, [collection, selectedValue, valueSelector]);

    const visibleOptions = useMemo<ComboboxOption<T>[]>(() => {
        return collection
            .filter((item) => !isOptionVisible || isOptionVisible(item))
            .map((item) => ({
                item,
                label: labelSelector(item),
                value: String(valueSelector(item)),
            }));
    }, [collection, isOptionVisible, labelSelector, valueSelector]);

    const comboboxCollection = useMemo(() => {
        const items =
            !isSearchable || !searchQuery.trim()
                ? visibleOptions
                : visibleOptions.filter((option) => contains(option.label, searchQuery));

        return createListCollection<ComboboxOption<T>>({
            items,
            itemToString: (option) => option.label,
            itemToValue: (option) => option.value,
        });
    }, [visibleOptions, isSearchable, searchQuery, contains]);

    const setMenuOpen = (nextOpen: boolean) => {
        if (nextOpen && menuPlacement === "auto" && controlRef.current) {
            const controlRect = controlRef.current.getBoundingClientRect();
            const spaceBelow = window.innerHeight - controlRect.bottom - VIEWPORT_OVERFLOW_PADDING;
            const minMenuHeight = MIN_VISIBLE_ROWS * OPTION_ROW_HEIGHT + MENU_VERTICAL_PADDING;
            setAutoFlip(spaceBelow < minMenuHeight);
        }

        setIsOpen(nextOpen);
        if (!nextOpen) {
            setSearchQuery("");
        }
    };

    const formatSelectedLabel = (): string => {
        if (!selectedItem) {
            return "";
        }

        const baseLabel = labelSelector(selectedItem);
        if (isOptionVisible && !isOptionVisible(selectedItem)) {
            return `${baseLabel} (${t("entity_account_inactive_suffix")})`;
        }

        return baseLabel;
    };

    const selectedOptionValue = selectedItem ? String(valueSelector(selectedItem)) : "";
    const defaultHighlightedValue = defaultOpen
        ? (visibleOptions.find((option) => option.value === selectedOptionValue) ?? visibleOptions[0])?.value
        : undefined;
    const selectedValues = useMemo(
        () => (selectedOptionValue ? [selectedOptionValue] : []),
        [selectedOptionValue]
    );
    const inputValue = isOpen && isSearchable ? searchQuery : formatSelectedLabel();

    const maxMenuHeight = maxRows * OPTION_ROW_HEIGHT + MENU_VERTICAL_PADDING;
    const snappedMaxHeight = `calc(round(down, min(${maxMenuHeight}px, var(--available-height, ${maxMenuHeight}px)) - ${MENU_VERTICAL_PADDING}px, ${OPTION_ROW_HEIGHT}px) + ${MENU_VERTICAL_PADDING}px)`;

    const positioning = useMemo(
        () => ({
            sameWidth: false,
            slide: true,
            placement: (menuPlacement === "top" ? "top-start" : "bottom-start") as "top-start" | "bottom-start",
            flip: menuPlacement === "auto" ? autoFlip : false,
            overflowPadding: VIEWPORT_OVERFLOW_PADDING,
        }),
        [menuPlacement, autoFlip]
    );

    return (
        <Combobox.Root
            collection={comboboxCollection}
            value={selectedValues}
            defaultHighlightedValue={defaultHighlightedValue}
            inputValue={inputValue}
            open={isOpen}
            disabled={isDisabled}
            size={size}
            closeOnSelect
            selectionBehavior="replace"
            positioning={positioning}
            onOpenChange={(details) => setMenuOpen(details.open)}
            onInputValueChange={(details) => {
                if (isSearchable && details.reason === "input-change") {
                    setSearchQuery(details.inputValue);
                }
            }}
            onValueChange={(details) => {
                const nextValue = details.value[0];
                if (!nextValue) {
                    onSelected(null as ValueType<T, IsClearable>);
                    setSearchQuery("");
                    return;
                }

                const matchedOption = visibleOptions.find((option) => option.value === nextValue);
                if (matchedOption) {
                    onSelected(matchedOption.item as ValueType<T, IsClearable>);
                    setSearchQuery("");
                }
            }}
        >
            <Combobox.Control ref={controlRef} position="relative">
                {!isOpen && selectedItem && iconSelector && (
                    <Box
                        position="absolute"
                        left={2.5}
                        top="50%"
                        transform="translateY(-50%)"
                        zIndex={1}
                        pointerEvents="none"
                        display="flex"
                        alignItems="center"
                    >
                        {iconSelector(selectedItem)}
                    </Box>
                )}
                <Combobox.Input
                    aria-label={ariaLabel}
                    autoFocus={defaultOpen}
                    placeholder={placeholder ?? ""}
                    readOnly={!isSearchable}
                    pl={!isOpen && selectedItem && iconSelector ? 9 : undefined}
                    cursor={isDisabled ? "not-allowed" : isSearchable ? "text" : "pointer"}
                    backgroundColor={isDisabled ? "background_secondary" : "background_primary"}
                    borderColor="border_primary"
                    color={isDisabled ? "text_secondary" : "text_primary"}
                    _placeholder={{ color: "text_secondary" }}
                    onClick={() => {
                        if (!isDisabled) {
                            setMenuOpen(!isOpen);
                        }
                    }}
                />
                <Combobox.IndicatorGroup>
                    {isClearable && selectedItem && !isDisabled && <Combobox.ClearTrigger />}
                    <Combobox.Trigger />
                </Combobox.IndicatorGroup>
            </Combobox.Control>

            {isOpen && (
                <Portal>
                    <Combobox.Positioner zIndex="popover" style={menuWidthStyles}>
                        <Combobox.Content
                            backgroundColor="background_primary"
                            borderColor="border_primary"
                            borderWidth="1px"
                            borderRadius="md"
                            boxShadow="lg"
                            maxH={snappedMaxHeight}
                            overflowY="auto"
                            py={`${MENU_VERTICAL_PADDING / 2}px`}
                        >
                            <Combobox.Empty px={3} py={2} color="text_secondary" fontSize="sm">
                                {t("dashboard_empty")}
                            </Combobox.Empty>
                            {comboboxCollection.items.map((option) => (
                                <Combobox.Item
                                    key={option.value}
                                    item={option}
                                    minH={`${OPTION_ROW_HEIGHT}px`}
                                    px={3}
                                    cursor="pointer"
                                    color="text_primary"
                                    _highlighted={{ backgroundColor: "background_secondary" }}
                                    _selected={{
                                        backgroundColor: "action_primary",
                                        color: "white",
                                    }}
                                >
                                    <HStack gap={2} minW={0} w="100%">
                                        {iconSelector?.(option.item)}
                                        <Combobox.ItemText minW={0} truncate>{option.label}</Combobox.ItemText>
                                    </HStack>
                                </Combobox.Item>
                            ))}
                        </Combobox.Content>
                    </Combobox.Positioner>
                </Portal>
            )}
        </Combobox.Root>
    );
};

export default BaseSelect;

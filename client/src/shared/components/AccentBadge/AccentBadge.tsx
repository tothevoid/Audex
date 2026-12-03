import { Badge, BadgeProps, Box } from '@chakra-ui/react';
import { SEMANTIC_TONE_STYLES, SemanticTone } from '@/theme';

export type AccentBadgeVariant = Exclude<SemanticTone, 'default'>;

export interface AccentBadgeProps extends Omit<BadgeProps, 'variant'> {
    variant?: AccentBadgeVariant;
    showDot?: boolean;
    children: React.ReactNode;
}

export const AccentBadge: React.FC<AccentBadgeProps> = ({
    variant = 'success',
    showDot = false,
    children,
    size = 'md',
    borderRadius = 'md',
    px = 3,
    py = 1,
    fontSize = 'xs',
    fontWeight = '600',
    borderWidth = '1px',
    ...rest
}) => {
    const styles = SEMANTIC_TONE_STYLES[variant];

    return (
        <Badge
            size={size}
            bg={styles.bg}
            color={styles.color}
            borderColor={styles.borderColor}
            borderWidth={borderWidth}
            borderRadius={borderRadius}
            px={px}
            py={py}
            fontSize={fontSize}
            fontWeight={fontWeight}
            {...rest}
        >
            {showDot && (
                <Box
                    as="span"
                    w="6px"
                    h="6px"
                    borderRadius="full"
                    bg={styles.color}
                    mr={1.5}
                    display="inline-block"
                />
            )}
            {children}
        </Badge>
    );
};

export default AccentBadge;

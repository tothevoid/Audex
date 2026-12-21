import React, { useState, useMemo } from 'react';
import { Flex, Image } from '@chakra-ui/react';
import { LuImage } from 'react-icons/lu';
import { Nullable } from '@/shared/utilities/nullable';

export type StoredIconSize = 'xs' | 'sm' | 'md' | 'lg' | 'xl' | number;
export type StoredIconShape = 'rounded' | 'circle' | 'square';

export interface StoredIconProps {
    src?: Nullable<string>;
    fallbackIcon?: React.ReactNode;
    size?: StoredIconSize;
    shape?: StoredIconShape;
    objectFit?: 'contain' | 'cover';
    alt?: string;
    title?: string;
    bg?: string;
    color?: string;
    border?: string;
}

const sizeConfig: Record<string, { dimension: string; iconSize: number; borderRadius: string }> = {
    xs: { dimension: '16px', iconSize: 12, borderRadius: '4px' },
    sm: { dimension: '24px', iconSize: 14, borderRadius: '4px' },
    md: { dimension: '32px', iconSize: 20, borderRadius: '4px' },
    lg: { dimension: '36px', iconSize: 22, borderRadius: '6px' },
    xl: { dimension: '48px', iconSize: 28, borderRadius: '8px' }
};

export const StoredIcon: React.FC<StoredIconProps> = ({
    src,
    fallbackIcon,
    size = 'md',
    shape = 'rounded',
    objectFit = 'contain',
    alt,
    title,
    bg = 'transparent',
    color = 'text_primary',
    border
}) => {
    const [imageState, setImageState] = useState<{
        source: typeof src;
        status: 'loading' | 'loaded' | 'failed';
    }>({ source: src, status: 'loading' });

    if (imageState.source !== src) {
        setImageState({ source: src, status: 'loading' });
    }

    const isImageLoaded = Boolean(src && imageState.source === src && imageState.status === 'loaded');
    const hasImageFailed = imageState.source === src && imageState.status === 'failed';

    const { dimensionStyle, iconPixelSize, roundedStyle } = useMemo(() => {
        if (typeof size === 'number') {
            const dimension = `${size}px`;
            const borderRadius = shape === 'circle' ? 'full' : shape === 'square' ? '0' : '4px';
            return {
                dimensionStyle: { width: dimension, height: dimension, minWidth: dimension, minHeight: dimension },
                iconPixelSize: Math.round(size * 0.6),
                roundedStyle: borderRadius
            };
        }

        const config = sizeConfig[size] || sizeConfig.md;
        const borderRadius = shape === 'circle' ? 'full' : shape === 'square' ? '0' : config.borderRadius;
        return {
            dimensionStyle: { width: config.dimension, height: config.dimension, minWidth: config.dimension, minHeight: config.dimension },
            iconPixelSize: config.iconSize,
            roundedStyle: borderRadius
        };
    }, [size, shape]);

    return (
        <Flex
            position="relative"
            {...dimensionStyle}
            borderRadius={roundedStyle}
            overflow="hidden"
            bg={bg}
            color={color}
            border={border}
            title={title ?? alt}
            flexShrink={0}
            display="inline-flex"
            alignItems="center"
            justifyContent="center"
        >
            {!isImageLoaded && (fallbackIcon ?? <LuImage size={iconPixelSize} color="var(--chakra-colors-text_secondary)" />)}
            {src && !hasImageFailed && (
                <Image
                    key={src}
                    src={src}
                    alt={alt ?? 'icon'}
                    fit={objectFit}
                    position="absolute"
                    inset={0}
                    w="100%"
                    h="100%"
                    visibility={isImageLoaded ? 'visible' : 'hidden'}
                    onLoad={() => setImageState({ source: src, status: 'loaded' })}
                    onError={() => setImageState({ source: src, status: 'failed' })}
                />
            )}
        </Flex>
    );
};

export default StoredIcon;

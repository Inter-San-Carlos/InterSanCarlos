import type { HTMLAttributes, ReactNode } from 'react'

export type GlassVariant = 'light' | 'dark' | 'gold'
export type GlassIntensity = 'subtle' | 'medium' | 'strong'
export type GlassElevation = 'none' | 'small' | 'medium'

type SurfaceElement = 'div' | 'section' | 'article' | 'aside' | 'header'

type GlassSurfaceProps = HTMLAttributes<HTMLElement> & {
  as?: SurfaceElement
  variant?: GlassVariant
  intensity?: GlassIntensity
  elevation?: GlassElevation
  children: ReactNode
}

export function GlassSurface({
  as: Element = 'div',
  variant = 'light',
  intensity = 'medium',
  elevation = 'small',
  className,
  children,
  ...props
}: GlassSurfaceProps) {
  const classes = [
    'glass-surface',
    `glass-surface--${variant}`,
    `glass-surface--${intensity}`,
    `glass-surface--elevation-${elevation}`,
    className ?? '',
  ]
    .filter(Boolean)
    .join(' ')

  return (
    <Element className={classes} {...props}>
      {children}
    </Element>
  )
}

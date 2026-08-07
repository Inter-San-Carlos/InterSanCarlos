import type { HTMLAttributes, ReactNode } from 'react'

type SurfaceElement = 'div' | 'section' | 'article' | 'aside'

type SolidSurfaceProps = HTMLAttributes<HTMLElement> & {
  as?: SurfaceElement
  density?: 'regular' | 'dense'
  children: ReactNode
}

export function SolidSurface({
  as: Element = 'div',
  density = 'regular',
  className,
  children,
  ...props
}: SolidSurfaceProps) {
  const classes = [
    'solid-surface',
    `solid-surface--${density}`,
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

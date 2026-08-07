import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { GlassSurface } from '@/design-system/primitives/GlassSurface'
import { SolidSurface } from '@/design-system/primitives/SolidSurface'

describe('surface primitives', () => {
  it('applies the requested glass material variants', () => {
    render(
      <GlassSurface
        as="section"
        variant="dark"
        intensity="strong"
        elevation="medium"
      >
        Navegacion
      </GlassSurface>,
    )

    expect(screen.getByText('Navegacion')).toHaveClass(
      'glass-surface--dark',
      'glass-surface--strong',
      'glass-surface--elevation-medium',
    )
  })

  it('keeps dense operational content on an opaque surface', () => {
    render(
      <SolidSurface as="section" density="dense">
        Sesiones
      </SolidSurface>,
    )

    expect(screen.getByText('Sesiones')).toHaveClass(
      'solid-surface',
      'solid-surface--dense',
    )
  })
})

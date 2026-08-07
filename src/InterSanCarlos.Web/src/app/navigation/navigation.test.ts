import { describe, expect, it } from 'vitest'
import {
  getVisibleNavigationItems,
  navigationRegistry,
} from '@/app/navigation/navigation'

describe('navigation registry', () => {
  it('only exposes implemented destinations', () => {
    const items = getVisibleNavigationItems([
      'players.view',
      'evaluations.view',
      'users.view',
    ])

    expect(items.map((item) => item.to)).toEqual([
      '/seguridad',
      '/seguridad/administracion',
    ])
    expect(items.every((item) => item.implemented)).toBe(true)
  })

  it('keeps future modules permission-bound in the central registry', () => {
    const players = navigationRegistry.find((item) => item.id === 'players')
    const administration = navigationRegistry.find(
      (item) => item.id === 'administration',
    )

    expect(players?.permission).toBe('players.view')
    expect(administration?.permission).toBe('users.view')
  })
})

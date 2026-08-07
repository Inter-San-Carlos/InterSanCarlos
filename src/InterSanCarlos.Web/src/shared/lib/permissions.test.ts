import { describe, expect, it } from 'vitest'
import {
  getEnabledModuleLabels,
  getRoleLabel,
} from '@/shared/lib/permissions'

describe('permissions helpers', () => {
  it('maps visible modules from granted permissions', () => {
    expect(
      getEnabledModuleLabels(['players.view', 'reports.view', 'audit.view']),
    ).toEqual(['Jugadores', 'Reportes'])
  })

  it('maps role labels for known roles', () => {
    expect(getRoleLabel('medical_staff')).toBe('Personal medico')
  })
})

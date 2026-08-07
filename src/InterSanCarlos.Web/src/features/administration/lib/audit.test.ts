import { describe, expect, it } from 'vitest'
import {
  formatAuditValue,
  getAuditChanges,
  parseAuditValues,
} from '@/features/administration/lib/audit'

describe('administration audit helpers', () => {
  it('returns only fields whose values changed', () => {
    const changes = getAuditChanges(
      JSON.stringify({ isActive: true, roles: ['coach'], email: 'a@isc.cr' }),
      JSON.stringify({
        isActive: true,
        roles: ['coach', 'admin_club'],
        email: 'b@isc.cr',
      }),
    )

    expect(changes).toEqual([
      {
        field: 'roles',
        before: ['coach'],
        after: ['coach', 'admin_club'],
      },
      { field: 'email', before: 'a@isc.cr', after: 'b@isc.cr' },
    ])
  })

  it('handles incomplete audit payloads without breaking the timeline', () => {
    expect(parseAuditValues('{invalid')).toBeNull()
    expect(getAuditChanges(null, JSON.stringify({ isActive: false }))).toEqual([
      { field: 'isActive', before: undefined, after: false },
    ])
    expect(formatAuditValue(undefined)).toBe('Sin valor')
  })
})

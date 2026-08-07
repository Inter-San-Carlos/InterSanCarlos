import { describe, expect, it } from 'vitest'
import { getAuthErrorMessage } from '@/shared/lib/authErrorMessages'

describe('getAuthErrorMessage', () => {
  it('returns the conflict message for existing email', () => {
    expect(
      getAuthErrorMessage('ExistingEmailConflict', 'Google', 'login'),
    ).toContain('Ya existe una cuenta')
  })

  it('returns the generic provider message when the error is unknown', () => {
    expect(getAuthErrorMessage('UnknownError', 'Facebook', 'link')).toContain(
      'No fue posible vincular Facebook.',
    )
  })
})

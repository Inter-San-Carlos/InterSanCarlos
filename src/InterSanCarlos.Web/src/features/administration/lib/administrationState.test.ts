import { describe, expect, it } from 'vitest'
import {
  buildCreateUserRequest,
  initialCreateUserState,
  toggleItem,
} from '@/features/administration/lib/administrationState'

describe('administration form state', () => {
  it('keeps new accounts pending email confirmation by default', () => {
    expect(initialCreateUserState.isActive).toBe(true)
    expect(initialCreateUserState.emailConfirmed).toBe(false)
  })

  it('normalizes optional values without changing access decisions', () => {
    const request = buildCreateUserRequest({
      ...initialCreateUserState,
      firstName: '  Maria ',
      lastName1: ' Rojas  ',
      identification: ' 1-1111-1111 ',
      email: ' maria@isc.cr ',
      password: 'Password-segura-2026',
      confirmPassword: 'Password-segura-2026',
      roles: ['coach'],
    })

    expect(request).toMatchObject({
      firstName: 'Maria',
      lastName1: 'Rojas',
      identification: '1-1111-1111',
      email: 'maria@isc.cr',
      lastName2: null,
      emailConfirmed: false,
      roles: ['coach'],
    })
  })

  it('adds and removes permission values without duplicates', () => {
    expect(toggleItem(['users.view'], 'users.update')).toEqual([
      'users.view',
      'users.update',
    ])
    expect(toggleItem(['users.view'], 'users.view')).toEqual([])
  })
})

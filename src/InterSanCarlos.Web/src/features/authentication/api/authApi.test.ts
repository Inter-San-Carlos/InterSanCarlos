import { beforeEach, describe, expect, it } from 'vitest'
import { buildExternalLoginUrl } from '@/features/authentication/api/authApi'

describe('buildExternalLoginUrl', () => {
  beforeEach(() => {
    window.localStorage.setItem(
      'isc.web.deviceFingerprint',
      'test-fingerprint',
    )
  })

  it('starts normal login with the protected login intent', () => {
    const url = buildExternalLoginUrl(
      'Google',
      {
        rememberMe: true,
        deviceName: 'Chrome en Windows',
        intent: 'login',
      },
      'https://localhost:5173',
    )

    expect(url.pathname).toBe('/api/auth/external/Google/start')
    expect(url.searchParams.get('intent')).toBe('login')
    expect(url.searchParams.get('rememberMe')).toBe('true')
  })

  it.each(['Google', 'Facebook']) (
    'starts %s registration with register intent',
    (provider) => {
      const url = buildExternalLoginUrl(
        provider,
        { intent: 'register' },
        'https://localhost:5173',
      )

      expect(url.pathname).toBe(`/api/auth/external/${provider}/start`)
      expect(url.searchParams.get('intent')).toBe('register')
    },
  )
})

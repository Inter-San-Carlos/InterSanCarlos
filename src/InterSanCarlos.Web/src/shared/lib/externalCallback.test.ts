import { describe, expect, it } from 'vitest'
import { resolveExternalCallbackDestination } from '@/shared/lib/externalCallback'

describe('resolveExternalCallbackDestination', () => {
  it('sends a newly created account to the temporary profile step', () => {
    expect(
      resolveExternalCallbackDestination({
        provider: 'Google',
        flow: 'login',
        intent: 'register',
        created: 'true',
      }),
    ).toBe('/registro/completar-perfil?provider=Google')
  })

  it('signs in an existing account without starting another creation', () => {
    expect(
      resolveExternalCallbackDestination({
        provider: 'Facebook',
        flow: 'login',
        intent: 'register',
        created: 'false',
      }),
    ).toBe('/seguridad?status=existing-account&provider=Facebook')
  })

  it('preserves the existing login and provider-link destinations', () => {
    expect(
      resolveExternalCallbackDestination({
        provider: 'Google',
        flow: 'login',
        intent: 'login',
        created: 'false',
      }),
    ).toBe('/seguridad?status=login&provider=Google')

    expect(
      resolveExternalCallbackDestination({
        provider: 'Google',
        flow: 'link',
        intent: 'login',
        created: 'false',
      }),
    ).toBe('/seguridad/proveedores?status=linked&provider=Google')
  })
})

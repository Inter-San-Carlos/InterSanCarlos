import { useEffect, useState, type FormEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { StatusMessage } from '@/design-system/components/StatusMessage'
import { Button } from '@/design-system/primitives/Button'
import { GlassSurface } from '@/design-system/primitives/GlassSurface'
import {
  fetchProviders,
  getErrorMessage,
  loginWithPassword,
  startExternalLogin,
  verifyMfaChallenge,
} from '@/features/authentication/api/authApi'
import { AuthHero } from '@/features/authentication/components/AuthHero'
import { ProviderButton } from '@/features/authentication/components/ProviderButton'
import { useAuth } from '@/shared/auth/useAuth'
import { usePageTitle } from '@/shared/hooks/usePageTitle'
import { getDefaultDeviceName } from '@/shared/lib/deviceFingerprint'
import type {
  ExternalAuthenticationProvider,
  MfaChallenge,
} from '@/shared/types/auth'

function resolveNextPath(value: string | null) {
  if (!value || !value.startsWith('/') || value.startsWith('//')) {
    return '/seguridad'
  }

  return value
}

export function LoginPage() {
  usePageTitle('Inter San Carlos | Login')

  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const { status, refresh } = useAuth()
  const [providers, setProviders] = useState<ExternalAuthenticationProvider[]>([])
  const [isLoadingProviders, setIsLoadingProviders] = useState(true)
  const [isStartingExternal, setIsStartingExternal] = useState(false)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [errorMessage, setErrorMessage] = useState<string | null>(null)
  const [mfaChallenge, setMfaChallenge] = useState<MfaChallenge | null>(null)
  const [mfaCode, setMfaCode] = useState('')
  const [mfaMethod, setMfaMethod] = useState<
    'authenticator' | 'recovery'
  >('authenticator')
  const [formState, setFormState] = useState({
    email: '',
    password: '',
    rememberMe: true,
  })

  const nextPath = resolveNextPath(searchParams.get('next'))

  useEffect(() => {
    if (status === 'authenticated') {
      navigate(nextPath, { replace: true })
    }
  }, [navigate, nextPath, status])

  useEffect(() => {
    let active = true

    async function loadProviders() {
      try {
        setIsLoadingProviders(true)
        const availableProviders = await fetchProviders()

        if (!active) {
          return
        }

        setProviders(availableProviders)
      } catch (error) {
        if (!active) {
          return
        }

        setErrorMessage(
          getErrorMessage(
            error,
            'No fue posible cargar los proveedores de acceso.',
          ),
        )
      } finally {
        if (active) {
          setIsLoadingProviders(false)
        }
      }
    }

    void loadProviders()

    return () => {
      active = false
    }
  }, [])

  function handleProviderSelection(provider: ExternalAuthenticationProvider) {
    setIsStartingExternal(true)
    setErrorMessage(null)

    startExternalLogin(provider.scheme, {
      rememberMe: formState.rememberMe,
      deviceName: getDefaultDeviceName(),
      intent: 'login',
    })
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setIsSubmitting(true)
    setErrorMessage(null)

    try {
      const response = await loginWithPassword({
        email: formState.email.trim(),
        password: formState.password,
        rememberMe: formState.rememberMe,
        deviceName: getDefaultDeviceName(),
      })

      if (response.requiresMfa && response.mfaChallenge) {
        setMfaChallenge(response.mfaChallenge)
        setMfaCode('')
        setFormState((current) => ({ ...current, password: '' }))
        return
      }

      await refresh()
      navigate(nextPath, { replace: true })
    } catch (error) {
      setErrorMessage(
        getErrorMessage(
          error,
          'No fue posible iniciar sesion con correo y contrasena.',
        ),
      )
    } finally {
      setIsSubmitting(false)
    }
  }

  async function handleMfaSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    if (!mfaChallenge) {
      return
    }

    setIsSubmitting(true)
    setErrorMessage(null)

    try {
      await verifyMfaChallenge({
        challengeToken: mfaChallenge.challengeToken,
        code: mfaCode.trim(),
        method: mfaMethod,
      })

      await refresh()
      navigate(nextPath, { replace: true })
    } catch (error) {
      setErrorMessage(
        getErrorMessage(error, 'No fue posible validar el segundo factor.'),
      )
    } finally {
      setIsSubmitting(false)
    }
  }

  const loginStatus = searchParams.get('status')
  const loginMessage =
    loginStatus === 'logged-out'
      ? 'Sesion cerrada correctamente.'
      : null

  return (
    <main className="auth-frame">
      <AuthHero />

      <section className="auth-panel" aria-labelledby="login-title">
        <GlassSurface
          intensity="strong"
          elevation="medium"
          className="auth-card auth-card--wide"
        >
          <div className="auth-card__header">
            <p className="section-kicker">Acceso</p>
            <h2 id="login-title" className="auth-card__title">
              Iniciar sesion
            </h2>
            <p className="auth-card__subtitle">
              Entra con tu correo y contrasena o usa un proveedor externo.
            </p>
          </div>

          {loginMessage ? (
            <StatusMessage tone="success" message={loginMessage} />
          ) : null}

          {errorMessage ? (
            <StatusMessage tone="error" message={errorMessage} />
          ) : null}

          {mfaChallenge ? (
            <form className="auth-form" onSubmit={handleMfaSubmit}>
              <StatusMessage
                tone="info"
                message="Ingresa el codigo de tu autenticador para completar el acceso."
              />

              <div className="field">
                <label htmlFor="mfa-code">
                  {mfaMethod === 'recovery'
                    ? 'Codigo de recuperacion'
                    : 'Codigo de autenticacion'}
                </label>
                <input
                  id="mfa-code"
                  className="text-input"
                  type="text"
                  inputMode={mfaMethod === 'recovery' ? 'text' : 'numeric'}
                  autoComplete="one-time-code"
                  value={mfaCode}
                  onChange={(event) => setMfaCode(event.target.value)}
                  required
                  autoFocus
                />
              </div>

              {mfaChallenge.allowedMethods.includes('recovery') ? (
                <label className="checkbox-row" htmlFor="mfa-recovery">
                  <input
                    id="mfa-recovery"
                    type="checkbox"
                    checked={mfaMethod === 'recovery'}
                    onChange={(event) => {
                      setMfaMethod(
                        event.target.checked ? 'recovery' : 'authenticator',
                      )
                      setMfaCode('')
                    }}
                  />
                  <span>Usar un codigo de recuperacion</span>
                </label>
              ) : null}

              <Button type="submit" block disabled={isSubmitting}>
                {isSubmitting ? 'Validando...' : 'Validar segundo factor'}
              </Button>
              <Button
                type="button"
                variant="secondary"
                block
                disabled={isSubmitting}
                onClick={() => {
                  setMfaChallenge(null)
                  setMfaCode('')
                  setMfaMethod('authenticator')
                }}
              >
                Cancelar
              </Button>
            </form>
          ) : (
          <form className="auth-form" onSubmit={handleSubmit}>
            <div className="field">
              <label htmlFor="login-email">Correo electronico</label>
              <input
                id="login-email"
                className="text-input"
                type="email"
                autoComplete="email"
                value={formState.email}
                onChange={(event) =>
                  setFormState((current) => ({
                    ...current,
                    email: event.target.value,
                  }))
                }
                required
              />
            </div>

            <div className="field">
              <label htmlFor="login-password">Contrasena</label>
              <input
                id="login-password"
                className="text-input"
                type="password"
                autoComplete="current-password"
                value={formState.password}
                onChange={(event) =>
                  setFormState((current) => ({
                    ...current,
                    password: event.target.value,
                  }))
                }
                required
              />
            </div>

            <label className="checkbox-row" htmlFor="remember-me">
              <input
                id="remember-me"
                type="checkbox"
                checked={formState.rememberMe}
                onChange={(event) =>
                  setFormState((current) => ({
                    ...current,
                    rememberMe: event.target.checked,
                  }))
                }
              />
              <span>Mantener la sesion en este dispositivo</span>
            </label>

            <Button
              type="submit"
              block
              disabled={isSubmitting || isStartingExternal}
            >
              {isSubmitting ? 'Ingresando...' : 'Entrar con correo'}
            </Button>
          </form>
          )}

          <p className="auth-form__helper">
            Si acabas de registrarte, primero confirma el correo que te envio
            Inter San Carlos.
          </p>

          <p className="auth-form__helper">
            &iquest;Olvidaste tu contrasena?{' '}
            <Link to="/recuperar" className="text-link">
              Solicitar enlace de restablecimiento
            </Link>
          </p>

          <div className="auth-divider" aria-hidden="true">
            <span>o continuar con</span>
          </div>

          <div className="auth-actions">
            {isLoadingProviders ? (
              <div className="inline-loading" role="status">
                <div className="page-loading__spinner" aria-hidden="true" />
                <span>Cargando proveedores...</span>
              </div>
            ) : providers.length > 0 ? (
              providers.map((provider) => (
                <ProviderButton
                  key={provider.scheme}
                  provider={provider}
                  onSelect={handleProviderSelection}
                  disabled={isSubmitting || isStartingExternal}
                />
              ))
            ) : (
              <div className="empty-panel">
                <p>No hay proveedores externos habilitados en este entorno.</p>
                <Button variant="secondary" onClick={() => window.location.reload()}>
                  Reintentar
                </Button>
              </div>
            )}
          </div>

          <p className="auth-card__privacy">
            Acceso protegido con sesiones seguras, bloqueo por intentos
            fallidos y verificacion de correo.
          </p>

          <p className="auth-card__switch">
            &iquest;No tienes una cuenta?{' '}
            <Link to="/registro" className="text-link">
              Crear cuenta
            </Link>
          </p>
        </GlassSurface>
      </section>
    </main>
  )
}

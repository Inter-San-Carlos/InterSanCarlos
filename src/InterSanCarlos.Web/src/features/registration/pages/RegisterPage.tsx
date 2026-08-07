import { useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { StatusMessage } from '@/design-system/components/StatusMessage'
import { Button } from '@/design-system/primitives/Button'
import { SolidSurface } from '@/design-system/primitives/SolidSurface'
import {
  fetchProviders,
  getErrorMessage,
  registerLocalAccount,
  startExternalLogin,
} from '@/features/authentication/api/authApi'
import { AuthHero } from '@/features/authentication/components/AuthHero'
import { ProviderButton } from '@/features/authentication/components/ProviderButton'
import { usePageTitle } from '@/shared/hooks/usePageTitle'
import { getDefaultDeviceName } from '@/shared/lib/deviceFingerprint'
import type { ExternalAuthenticationProvider } from '@/shared/types/auth'

const supportedRegistrationProviders = new Set(['Google', 'Facebook'])

function getRegistrationLabel(provider: ExternalAuthenticationProvider) {
  return `Registrarme con ${provider.scheme}`
}

const initialFormState = {
  firstName: '',
  lastName1: '',
  lastName2: '',
  identification: '',
  birthDate: '',
  email: '',
  phone: '',
  nationality: '',
  address: '',
  password: '',
  confirmPassword: '',
}

export function RegisterPage() {
  usePageTitle('Inter San Carlos | Crear cuenta')

  const [providers, setProviders] = useState<ExternalAuthenticationProvider[]>([])
  const [isLoadingProviders, setIsLoadingProviders] = useState(true)
  const [isStartingExternal, setIsStartingExternal] = useState(false)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [errorMessage, setErrorMessage] = useState<string | null>(null)
  const [successMessage, setSuccessMessage] = useState<string | null>(null)
  const [formState, setFormState] = useState(initialFormState)

  useEffect(() => {
    let active = true

    async function loadProviders() {
      try {
        setIsLoadingProviders(true)
        const availableProviders = await fetchProviders()

        if (!active) {
          return
        }

        setProviders(
          availableProviders.filter((provider) =>
            supportedRegistrationProviders.has(provider.scheme),
          ),
        )
      } catch (error) {
        if (!active) {
          return
        }

        setErrorMessage(
          getErrorMessage(
            error,
            'No fue posible cargar las opciones de registro.',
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
    setSuccessMessage(null)

    startExternalLogin(provider.scheme, {
      rememberMe: true,
      deviceName: getDefaultDeviceName(),
      intent: 'register',
    })
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setIsSubmitting(true)
    setErrorMessage(null)
    setSuccessMessage(null)

    try {
      const result = await registerLocalAccount({
        firstName: formState.firstName.trim(),
        lastName1: formState.lastName1.trim(),
        lastName2: formState.lastName2.trim() || null,
        identification: formState.identification.trim(),
        birthDate: formState.birthDate,
        email: formState.email.trim(),
        phone: formState.phone.trim(),
        nationality: formState.nationality.trim(),
        address: formState.address.trim(),
        password: formState.password,
        confirmPassword: formState.confirmPassword,
      })

      setFormState(initialFormState)
      setSuccessMessage(
        result.requiresEmailConfirmation
          ? `Cuenta creada para ${result.email}. Revisa tu correo y usa el enlace de verificacion antes de iniciar sesion.`
          : `Cuenta creada para ${result.email}.`,
      )
    } catch (error) {
      setErrorMessage(
        getErrorMessage(
          error,
          'No fue posible crear la cuenta en este momento.',
        ),
      )
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <main className="auth-frame">
      <AuthHero />

      <section className="auth-panel" aria-labelledby="register-title">
        <SolidSurface className="auth-card auth-card--wide auth-card--registration">
          <div className="auth-card__header">
            <p className="section-kicker">Registro</p>
            <h2 id="register-title" className="auth-card__title">
              Crear cuenta
            </h2>
            <p className="auth-card__subtitle">
              Completa tus datos personales para crear una cuenta local.
            </p>
          </div>

          {successMessage ? (
            <StatusMessage tone="success" message={successMessage} />
          ) : null}

          {errorMessage ? (
            <StatusMessage tone="error" message={errorMessage} />
          ) : null}

          <form className="auth-form" onSubmit={handleSubmit}>
            <div className="field-grid field-grid--two">
              <div className="field">
                <label htmlFor="register-first-name">Nombre</label>
                <input
                  id="register-first-name"
                  className="text-input"
                  type="text"
                  autoComplete="given-name"
                  value={formState.firstName}
                  onChange={(event) =>
                    setFormState((current) => ({
                      ...current,
                      firstName: event.target.value,
                    }))
                  }
                  required
                />
              </div>

              <div className="field">
                <label htmlFor="register-last-name-1">Primer apellido</label>
                <input
                  id="register-last-name-1"
                  className="text-input"
                  type="text"
                  autoComplete="family-name"
                  value={formState.lastName1}
                  onChange={(event) =>
                    setFormState((current) => ({
                      ...current,
                      lastName1: event.target.value,
                    }))
                  }
                  required
                />
              </div>
            </div>

            <div className="field-grid field-grid--two">
              <div className="field">
                <label htmlFor="register-last-name-2">Segundo apellido</label>
                <input
                  id="register-last-name-2"
                  className="text-input"
                  type="text"
                  value={formState.lastName2}
                  onChange={(event) =>
                    setFormState((current) => ({
                      ...current,
                      lastName2: event.target.value,
                    }))
                  }
                />
              </div>

              <div className="field">
                <label htmlFor="register-identification">Identificacion</label>
                <input
                  id="register-identification"
                  className="text-input"
                  type="text"
                  value={formState.identification}
                  onChange={(event) =>
                    setFormState((current) => ({
                      ...current,
                      identification: event.target.value,
                    }))
                  }
                  required
                />
              </div>
            </div>

            <div className="field-grid field-grid--two">
              <div className="field">
                <label htmlFor="register-birth-date">Fecha de nacimiento</label>
                <input
                  id="register-birth-date"
                  className="text-input"
                  type="date"
                  value={formState.birthDate}
                  onChange={(event) =>
                    setFormState((current) => ({
                      ...current,
                      birthDate: event.target.value,
                    }))
                  }
                  required
                />
              </div>

              <div className="field">
                <label htmlFor="register-phone">Telefono</label>
                <input
                  id="register-phone"
                  className="text-input"
                  type="tel"
                  autoComplete="tel"
                  value={formState.phone}
                  onChange={(event) =>
                    setFormState((current) => ({
                      ...current,
                      phone: event.target.value,
                    }))
                  }
                  required
                />
              </div>
            </div>

            <div className="field-grid field-grid--two">
              <div className="field">
                <label htmlFor="register-email">Correo electronico</label>
                <input
                  id="register-email"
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
                <label htmlFor="register-nationality">Nacionalidad</label>
                <input
                  id="register-nationality"
                  className="text-input"
                  type="text"
                  autoComplete="country-name"
                  value={formState.nationality}
                  onChange={(event) =>
                    setFormState((current) => ({
                      ...current,
                      nationality: event.target.value,
                    }))
                  }
                  required
                />
              </div>
            </div>

            <div className="field">
              <label htmlFor="register-address">Direccion</label>
              <textarea
                id="register-address"
                className="text-area"
                rows={3}
                autoComplete="street-address"
                value={formState.address}
                onChange={(event) =>
                  setFormState((current) => ({
                    ...current,
                    address: event.target.value,
                  }))
                }
                required
              />
            </div>

            <div className="field-grid field-grid--two">
              <div className="field">
                <label htmlFor="register-password">Contrasena</label>
                <input
                  id="register-password"
                  className="text-input"
                  type="password"
                  autoComplete="new-password"
                  minLength={12}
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

              <div className="field">
                <label htmlFor="register-confirm-password">
                  Confirmar contrasena
                </label>
                <input
                  id="register-confirm-password"
                  className="text-input"
                  type="password"
                  autoComplete="new-password"
                  minLength={12}
                  value={formState.confirmPassword}
                  onChange={(event) =>
                    setFormState((current) => ({
                      ...current,
                      confirmPassword: event.target.value,
                    }))
                  }
                  required
                />
              </div>
            </div>

            <Button
              type="submit"
              block
              disabled={isSubmitting || isStartingExternal}
            >
              {isSubmitting ? 'Creando cuenta...' : 'Crear cuenta'}
            </Button>
          </form>

          <p className="auth-form__helper">
            El primer acceso quedara habilitado cuando confirmes el correo de
            verificacion.
          </p>

          <div className="auth-divider" aria-hidden="true">
            <span>o registrarte con</span>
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
                  label={getRegistrationLabel(provider)}
                  onSelect={handleProviderSelection}
                  disabled={isSubmitting || isStartingExternal}
                />
              ))
            ) : (
              <div className="empty-panel">
                <p>No hay proveedores externos habilitados para crear cuentas.</p>
                <Button
                  variant="secondary"
                  onClick={() => window.location.reload()}
                >
                  Reintentar
                </Button>
              </div>
            )}
          </div>

          <p className="auth-card__legal">
            Al registrarte aceptas los{' '}
            <a
              href="https://intersancarlos.com/terminos"
              target="_blank"
              rel="noreferrer"
            >
              terminos
            </a>{' '}
            y la{' '}
            <a
              href="https://intersancarlos.com/privacidad"
              target="_blank"
              rel="noreferrer"
            >
              politica de privacidad
            </a>
            .
          </p>

          <p className="auth-card__switch">
            &iquest;Ya tienes una cuenta?{' '}
            <Link to="/login" className="text-link">
              Iniciar sesion
            </Link>
          </p>
        </SolidSurface>
      </section>
    </main>
  )
}

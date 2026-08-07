import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { StatusMessage } from '@/design-system/components/StatusMessage'
import { Button } from '@/design-system/primitives/Button'
import {
  getErrorMessage,
  requestPasswordReset,
} from '@/features/authentication/api/authApi'
import { AuthHero } from '@/features/authentication/components/AuthHero'
import { usePageTitle } from '@/shared/hooks/usePageTitle'

export function ForgotPasswordPage() {
  usePageTitle('Inter San Carlos | Recuperar contrasena')

  const [email, setEmail] = useState('')
  const [busy, setBusy] = useState(false)
  const [errorMessage, setErrorMessage] = useState<string | null>(null)
  const [successMessage, setSuccessMessage] = useState<string | null>(null)

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    try {
      setBusy(true)
      setErrorMessage(null)
      const response = await requestPasswordReset({
        email: email.trim(),
      })

      setSuccessMessage(response.message)
    } catch (error) {
      setErrorMessage(
        getErrorMessage(
          error,
          'No fue posible iniciar la recuperacion de contrasena.',
        ),
      )
    } finally {
      setBusy(false)
    }
  }

  return (
    <main className="auth-frame">
      <AuthHero />

      <section className="auth-panel" aria-labelledby="forgot-password-title">
        <div className="auth-card">
          <div className="auth-card__header">
            <p className="section-kicker">Recuperacion</p>
            <h2 id="forgot-password-title" className="auth-card__title">
              Recuperar contrasena
            </h2>
            <p className="auth-card__subtitle">
              Escribe tu correo y te enviaremos un enlace para restablecer el
              acceso.
            </p>
          </div>

          {successMessage ? (
            <StatusMessage tone="success" message={successMessage} />
          ) : null}

          {errorMessage ? (
            <StatusMessage tone="error" message={errorMessage} />
          ) : null}

          <form className="auth-form" onSubmit={handleSubmit}>
            <div className="field">
              <label htmlFor="forgot-password-email">Correo electronico</label>
              <input
                id="forgot-password-email"
                data-autofocus
                className="text-input"
                type="email"
                autoComplete="email"
                value={email}
                onChange={(event) => setEmail(event.target.value)}
                required
              />
            </div>

            <Button type="submit" block disabled={busy}>
              {busy ? 'Enviando...' : 'Enviar enlace'}
            </Button>
          </form>

          <p className="auth-card__switch">
            <Link to="/login" className="text-link">
              Volver al inicio de sesion
            </Link>
          </p>
        </div>
      </section>
    </main>
  )
}

import { useMemo, useState, type FormEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { StatusMessage } from '@/design-system/components/StatusMessage'
import { Button } from '@/design-system/primitives/Button'
import {
  getErrorMessage,
  resetPassword,
} from '@/features/authentication/api/authApi'
import { AuthHero } from '@/features/authentication/components/AuthHero'
import { usePageTitle } from '@/shared/hooks/usePageTitle'

function isGuid(value: string | null) {
  return Boolean(
    value &&
      /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i.test(
        value,
      ),
  )
}

export function ResetPasswordPage() {
  usePageTitle('Inter San Carlos | Restablecer contrasena')

  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const [password, setPassword] = useState('')
  const [confirmPassword, setConfirmPassword] = useState('')
  const [busy, setBusy] = useState(false)
  const [errorMessage, setErrorMessage] = useState<string | null>(null)
  const [successMessage, setSuccessMessage] = useState<string | null>(null)

  const userId = searchParams.get('userId')
  const code = searchParams.get('code')
  const isValidLink = useMemo(
    () => isGuid(userId) && Boolean(code),
    [code, userId],
  )

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    if (!userId || !code) {
      setErrorMessage('El enlace de restablecimiento no es valido.')
      return
    }

    try {
      setBusy(true)
      setErrorMessage(null)

      await resetPassword({
        userId,
        code,
        password,
        confirmPassword,
      })

      setSuccessMessage(
        'La contrasena fue actualizada correctamente. Ya puedes iniciar sesion.',
      )

      window.setTimeout(() => {
        navigate('/login', { replace: true })
      }, 1800)
    } catch (error) {
      setErrorMessage(
        getErrorMessage(
          error,
          'No fue posible restablecer la contrasena.',
        ),
      )
    } finally {
      setBusy(false)
    }
  }

  return (
    <main className="auth-frame">
      <AuthHero />

      <section className="auth-panel" aria-labelledby="reset-password-title">
        <div className="auth-card">
          <div className="auth-card__header">
            <p className="section-kicker">Recuperacion</p>
            <h2 id="reset-password-title" className="auth-card__title">
              Restablecer contrasena
            </h2>
            <p className="auth-card__subtitle">
              Define una nueva contrasena segura para volver a entrar.
            </p>
          </div>

          {!isValidLink ? (
            <StatusMessage
              tone="error"
              message="El enlace de restablecimiento no es valido o esta incompleto."
            />
          ) : null}

          {successMessage ? (
            <StatusMessage tone="success" message={successMessage} />
          ) : null}

          {errorMessage ? (
            <StatusMessage tone="error" message={errorMessage} />
          ) : null}

          <form className="auth-form" onSubmit={handleSubmit}>
            <div className="field">
              <label htmlFor="reset-password-new">Nueva contrasena</label>
              <input
                id="reset-password-new"
                data-autofocus
                className="text-input"
                type="password"
                autoComplete="new-password"
                minLength={12}
                value={password}
                onChange={(event) => setPassword(event.target.value)}
                disabled={!isValidLink}
                required
              />
            </div>

            <div className="field">
              <label htmlFor="reset-password-confirm">
                Confirmar contrasena
              </label>
              <input
                id="reset-password-confirm"
                className="text-input"
                type="password"
                autoComplete="new-password"
                minLength={12}
                value={confirmPassword}
                onChange={(event) => setConfirmPassword(event.target.value)}
                disabled={!isValidLink}
                required
              />
            </div>

            <Button type="submit" block disabled={busy || !isValidLink}>
              {busy ? 'Guardando...' : 'Actualizar contrasena'}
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

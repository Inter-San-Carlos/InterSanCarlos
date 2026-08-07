import { useEffect, useState, type FormEvent } from 'react'
import { SectionHeader } from '@/design-system/components/SectionHeader'
import { StatusMessage } from '@/design-system/components/StatusMessage'
import { Button } from '@/design-system/primitives/Button'
import { SolidSurface } from '@/design-system/primitives/SolidSurface'
import {
  beginAuthenticatorSetup,
  enableAuthenticator,
  fetchMfaStatus,
  getErrorMessage,
  regenerateRecoveryCodes,
} from '@/features/authentication/api/authApi'
import { usePageTitle } from '@/shared/hooks/usePageTitle'
import type {
  AuthenticatorSetup,
  MfaStatus,
} from '@/shared/types/auth'

export function MfaSettingsPage() {
  usePageTitle('Inter San Carlos | Segundo factor')

  const [status, setStatus] = useState<MfaStatus | null>(null)
  const [setup, setSetup] = useState<AuthenticatorSetup | null>(null)
  const [code, setCode] = useState('')
  const [recoveryCodes, setRecoveryCodes] = useState<string[]>([])
  const [isBusy, setIsBusy] = useState(false)
  const [errorMessage, setErrorMessage] = useState<string | null>(null)

  useEffect(() => {
    void fetchMfaStatus()
      .then(setStatus)
      .catch((error) =>
        setErrorMessage(
          getErrorMessage(error, 'No fue posible cargar el estado de MFA.'),
        ),
      )
  }, [])

  async function startSetup() {
    setIsBusy(true)
    setErrorMessage(null)

    try {
      setSetup(await beginAuthenticatorSetup())
    } catch (error) {
      setErrorMessage(
        getErrorMessage(error, 'No fue posible iniciar el enrolamiento MFA.'),
      )
    } finally {
      setIsBusy(false)
    }
  }

  async function finishSetup(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setIsBusy(true)
    setErrorMessage(null)

    try {
      const result = await enableAuthenticator(code.trim())
      setRecoveryCodes(result.recoveryCodes)
      setStatus(await fetchMfaStatus())
      setSetup(null)
      setCode('')
    } catch (error) {
      setErrorMessage(
        getErrorMessage(error, 'No fue posible activar el segundo factor.'),
      )
    } finally {
      setIsBusy(false)
    }
  }

  async function regenerateCodes() {
    setIsBusy(true)
    setErrorMessage(null)

    try {
      const result = await regenerateRecoveryCodes()
      setRecoveryCodes(result.recoveryCodes)
      setStatus(await fetchMfaStatus())
    } catch (error) {
      setErrorMessage(
        getErrorMessage(
          error,
          'No fue posible regenerar los codigos de recuperacion.',
        ),
      )
    } finally {
      setIsBusy(false)
    }
  }

  return (
    <div className="page-stack">
      <SectionHeader
        kicker="Seguridad"
        title="Autenticacion multifactor"
        subtitle="Protege la cuenta con una aplicacion autenticadora y codigos de recuperacion de un solo uso."
      />

      {errorMessage ? (
        <StatusMessage tone="error" message={errorMessage} />
      ) : null}

      {recoveryCodes.length > 0 ? (
        <SolidSurface as="section" className="surface-block">
          <StatusMessage
            tone="success"
            message="Guarda estos codigos ahora. No volveran a mostrarse y cada uno funciona una sola vez."
          />
          <ul className="module-list" aria-label="Codigos de recuperacion">
            {recoveryCodes.map((recoveryCode) => (
              <li key={recoveryCode}>
                <code>{recoveryCode}</code>
              </li>
            ))}
          </ul>
        </SolidSurface>
      ) : null}

      <SolidSurface as="section" className="surface-block">
        <SectionHeader
          kicker="Estado"
          title={status?.twoFactorEnabled ? 'MFA activa' : 'MFA pendiente'}
          subtitle={
            status?.twoFactorEnabled
              ? `${status.recoveryCodesRemaining} codigos de recuperacion disponibles.`
              : 'Las cuentas administrativas deben completar este enrolamiento antes de recibir un rol privilegiado.'
          }
        />

        {status?.twoFactorEnabled ? (
          <Button
            variant="secondary"
            disabled={isBusy}
            onClick={() => void regenerateCodes()}
          >
            {isBusy ? 'Generando...' : 'Regenerar codigos de recuperacion'}
          </Button>
        ) : setup ? (
          <form className="auth-form" onSubmit={finishSetup}>
            <div className="field">
              <label htmlFor="mfa-shared-key">Clave manual</label>
              <input
                id="mfa-shared-key"
                className="text-input"
                value={setup.sharedKey}
                readOnly
              />
            </div>
            <p className="auth-form__helper">
              Agrega la clave a Microsoft Authenticator, Google Authenticator o
              una aplicacion TOTP compatible.
            </p>
            <div className="field">
              <label htmlFor="mfa-enable-code">Codigo de seis digitos</label>
              <input
                id="mfa-enable-code"
                className="text-input"
                inputMode="numeric"
                autoComplete="one-time-code"
                value={code}
                onChange={(event) => setCode(event.target.value)}
                required
                autoFocus
              />
            </div>
            <Button type="submit" disabled={isBusy}>
              {isBusy ? 'Activando...' : 'Activar MFA'}
            </Button>
          </form>
        ) : (
          <Button disabled={isBusy || status === null} onClick={() => void startSetup()}>
            {isBusy ? 'Preparando...' : 'Configurar autenticador'}
          </Button>
        )}
      </SolidSurface>
    </div>
  )
}

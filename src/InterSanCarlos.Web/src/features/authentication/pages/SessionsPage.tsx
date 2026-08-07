import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { SectionHeader } from '@/design-system/components/SectionHeader'
import { StatusMessage } from '@/design-system/components/StatusMessage'
import { Button } from '@/design-system/primitives/Button'
import { SolidSurface } from '@/design-system/primitives/SolidSurface'
import {
  fetchSessions,
  revokeOtherSessions,
  revokeSession,
} from '@/features/authentication/api/authApi'
import { SessionRow } from '@/features/authentication/components/SessionRow'
import { useAuth } from '@/shared/auth/useAuth'
import { usePageTitle } from '@/shared/hooks/usePageTitle'
import type { UserSession } from '@/shared/types/auth'

export function SessionsPage() {
  usePageTitle('Inter San Carlos | Sesiones activas')

  const navigate = useNavigate()
  const { refresh } = useAuth()
  const [sessions, setSessions] = useState<UserSession[]>([])
  const [busySessionId, setBusySessionId] = useState<string | null>(null)
  const [feedback, setFeedback] = useState<string | null>(null)
  const [errorMessage, setErrorMessage] = useState<string | null>(null)

  useEffect(() => {
    let active = true

    async function loadSessions() {
      try {
        const currentSessions = await fetchSessions()

        if (!active) {
          return
        }

        setSessions(currentSessions)
        setErrorMessage(null)
      } catch (error) {
        if (!active) {
          return
        }

        setErrorMessage(
          error instanceof Error
            ? error.message
            : 'No fue posible cargar las sesiones.',
        )
      }
    }

    void loadSessions()

    return () => {
      active = false
    }
  }, [])

  async function reloadSessions() {
    const currentSessions = await fetchSessions()
    setSessions(currentSessions)
  }

  async function handleRevokeSession(session: UserSession) {
    try {
      setBusySessionId(session.userSessionId)
      await revokeSession(session.userSessionId)

      if (session.isCurrent) {
        await refresh()
        navigate('/login?status=logged-out', { replace: true })
        return
      }

      await reloadSessions()
      setFeedback('Sesion revocada correctamente.')
      setErrorMessage(null)
    } catch (error) {
      setErrorMessage(
        error instanceof Error
          ? error.message
          : 'No fue posible revocar la sesion.',
      )
    } finally {
      setBusySessionId(null)
    }
  }

  async function handleRevokeOthers() {
    try {
      setBusySessionId('__others__')
      const result = await revokeOtherSessions()
      await reloadSessions()

      setFeedback(
        result.revokedSessions > 0
          ? `${result.revokedSessions} sesiones revocadas.`
          : 'No habia otras sesiones activas.',
      )
      setErrorMessage(null)
    } catch (error) {
      setErrorMessage(
        error instanceof Error
          ? error.message
          : 'No fue posible revocar las demas sesiones.',
      )
    } finally {
      setBusySessionId(null)
    }
  }

  const activeOtherSessions = sessions.filter(
    (session) => !session.isCurrent && !session.revokedAtUtc,
  )

  return (
    <div className="page-stack">
      <SectionHeader
        kicker="Seguridad"
        title="Sesiones activas"
        subtitle="Revisa actividad reciente, vencimiento y riesgo antes de revocar acceso."
      />

      <div className="page-toolbar">
        <Button
          variant="secondary"
          onClick={handleRevokeOthers}
          disabled={busySessionId === '__others__'}
        >
          Cerrar las demas sesiones
        </Button>
        <span className="page-toolbar__count">
          {activeOtherSessions.length} sesion
          {activeOtherSessions.length === 1 ? '' : 'es'} adicional
          {activeOtherSessions.length === 1 ? '' : 'es'}
        </span>
      </div>

      {feedback ? <StatusMessage tone="success" message={feedback} /> : null}
      {errorMessage ? (
        <StatusMessage tone="error" message={errorMessage} />
      ) : null}

      <SolidSurface
        as="section"
        density="dense"
        className="surface-block surface-block--dense"
      >
        {sessions.map((session) => (
          <SessionRow
            key={session.userSessionId}
            session={session}
            busy={busySessionId === session.userSessionId}
            onRevoke={handleRevokeSession}
          />
        ))}
      </SolidSurface>
    </div>
  )
}

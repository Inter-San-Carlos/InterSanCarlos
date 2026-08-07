import { Button } from '@/design-system/primitives/Button'
import { formatDateTime } from '@/shared/lib/date'
import type { UserSession } from '@/shared/types/auth'

type SessionRowProps = {
  session: UserSession
  busy?: boolean
  onRevoke: (session: UserSession) => void
}

function getRiskTone(riskLevel: string) {
  const normalized = riskLevel.toLowerCase()

  if (normalized.includes('critical') || normalized.includes('high')) {
    return 'is-danger'
  }

  if (normalized.includes('medium')) {
    return 'is-warning'
  }

  return 'is-success'
}

function getSessionState(session: UserSession) {
  if (session.revokedAtUtc) {
    return 'Revocada'
  }

  if (session.isCurrent) {
    return 'Sesion actual'
  }

  return 'Activa'
}

export function SessionRow({
  session,
  busy = false,
  onRevoke,
}: SessionRowProps) {
  const disabled = busy || Boolean(session.revokedAtUtc)

  return (
    <article className="session-row">
      <div className="session-row__identity">
        <p className="session-row__device">
          {session.deviceName || 'Dispositivo sin nombre'}
        </p>
        <p className="session-row__meta">
          {session.ipAddressMasked || 'IP no disponible'}
        </p>
      </div>

      <div className="session-row__status">
        <span
          className={[
            'status-chip',
            session.revokedAtUtc ? 'is-muted' : 'is-success',
          ]
            .filter(Boolean)
            .join(' ')}
        >
          {getSessionState(session)}
        </span>
        <span className={['status-chip', getRiskTone(session.riskLevel)].join(' ')}>
          Riesgo {session.riskLevel}
        </span>
      </div>

      <div className="session-row__timeline">
        <dl>
          <div>
            <dt>Inicio</dt>
            <dd>{formatDateTime(session.issuedAtUtc)}</dd>
          </div>
          <div>
            <dt>Actividad</dt>
            <dd>{formatDateTime(session.lastActivityAtUtc)}</dd>
          </div>
          <div>
            <dt>Vence</dt>
            <dd>{formatDateTime(session.expiresAtUtc)}</dd>
          </div>
        </dl>
      </div>

      <div className="session-row__action">
        <Button
          variant={session.isCurrent ? 'danger' : 'secondary'}
          onClick={() => onRevoke(session)}
          disabled={disabled}
        >
          {session.isCurrent ? 'Cerrar aqui' : 'Revocar'}
        </Button>
      </div>
    </article>
  )
}

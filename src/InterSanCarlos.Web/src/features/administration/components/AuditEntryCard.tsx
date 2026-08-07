import { formatDateTime } from '@/shared/lib/date'
import type { AuditEntry } from '@/shared/types/administration'
import {
  formatAuditValue,
  getAuditActionLabel,
  getAuditChanges,
  getAuditFieldLabel,
} from '@/features/administration/lib/audit'

type AuditEntryCardProps = {
  entry: AuditEntry
}

export function AuditEntryCard({ entry }: AuditEntryCardProps) {
  const changes = getAuditChanges(entry.oldValuesJson, entry.newValuesJson)

  return (
    <details className="ops-audit-entry">
      <summary>
        <span className="ops-audit-entry__marker" aria-hidden="true" />
        <span className="ops-audit-entry__main">
          <span className={`ops-audit-source is-${entry.source}`}>
            {entry.source === 'authentication' ? 'Acceso' : 'Cambio'}
          </span>
          <strong>
            {getAuditActionLabel(entry.action)}
            {entry.wasSuccessful !== null ? (
              <span
                className={
                  entry.wasSuccessful
                    ? 'ops-audit-result is-success'
                    : 'ops-audit-result is-danger'
                }
              >
                {entry.wasSuccessful ? 'Exitoso' : 'Fallido'}
              </span>
            ) : null}
          </strong>
          <small>
            {entry.userEmail ?? 'Proceso del sistema'} · {entry.tableName}
          </small>
        </span>
        <time dateTime={entry.occurredAtUtc}>
          {formatDateTime(entry.occurredAtUtc)}
        </time>
      </summary>

      <div className="ops-audit-entry__detail">
        {changes.length > 0 ? (
          <div className="ops-change-list">
            {changes.map((change) => (
              <div className="ops-change" key={change.field}>
                <strong>{getAuditFieldLabel(change.field)}</strong>
                <span>{formatAuditValue(change.before)}</span>
                <span aria-hidden="true">→</span>
                <span>{formatAuditValue(change.after)}</span>
              </div>
            ))}
          </div>
        ) : (
          <p className="muted-copy">El evento no contiene valores comparables.</p>
        )}

        <dl className="ops-trace-data">
          <div>
            <dt>IP</dt>
            <dd>{entry.ipAddressMasked ?? 'No disponible'}</dd>
          </div>
          <div>
            <dt>Registro</dt>
            <dd>{entry.recordId ?? 'No aplica'}</dd>
          </div>
          <div>
            <dt>Correlacion</dt>
            <dd>{entry.correlationId}</dd>
          </div>
          {entry.riskScore !== null ? (
            <div>
              <dt>Riesgo</dt>
              <dd>{entry.riskScore}/100</dd>
            </div>
          ) : null}
        </dl>
      </div>
    </details>
  )
}

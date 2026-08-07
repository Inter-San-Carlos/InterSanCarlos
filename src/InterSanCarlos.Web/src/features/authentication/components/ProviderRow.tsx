import { Button } from '@/design-system/primitives/Button'
import type { ExternalAuthenticationProvider, ExternalLogin } from '@/shared/types/auth'

type ProviderRowProps = {
  provider: ExternalAuthenticationProvider
  linkedLogin?: ExternalLogin
  loading?: boolean
  onLink: (provider: ExternalAuthenticationProvider) => void
  onUnlink: (provider: ExternalAuthenticationProvider) => void
}

export function ProviderRow({
  provider,
  linkedLogin,
  loading = false,
  onLink,
  onUnlink,
}: ProviderRowProps) {
  const linked = Boolean(linkedLogin)

  return (
    <article className="provider-row">
      <div>
        <p className="provider-row__name">{provider.displayName}</p>
        <p className="provider-row__meta">
          {linked ? 'Vinculado a esta cuenta' : 'Disponible para vincular'}
        </p>
      </div>

      <div className="provider-row__actions">
        <span className={linked ? 'status-chip is-success' : 'status-chip'}>
          {linked ? 'Vinculado' : 'Disponible'}
        </span>

        {linked ? (
          <Button
            variant="ghost"
            onClick={() => onUnlink(provider)}
            disabled={loading}
          >
            Desvincular
          </Button>
        ) : (
          <Button
            variant="secondary"
            onClick={() => onLink(provider)}
            disabled={loading}
          >
            Vincular
          </Button>
        )}
      </div>
    </article>
  )
}

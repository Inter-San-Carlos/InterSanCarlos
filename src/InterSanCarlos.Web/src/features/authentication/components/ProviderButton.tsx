import { Button } from '@/design-system/primitives/Button'
import type { ExternalAuthenticationProvider } from '@/shared/types/auth'

type ProviderButtonProps = {
  provider: ExternalAuthenticationProvider
  onSelect: (provider: ExternalAuthenticationProvider) => void
  disabled?: boolean
  label?: string
}

function providerMark(scheme: string) {
  if (scheme === 'Google') {
    return 'G'
  }

  if (scheme === 'Facebook') {
    return 'f'
  }

  return scheme.slice(0, 1).toUpperCase()
}

export function ProviderButton({
  provider,
  onSelect,
  disabled = false,
  label,
}: ProviderButtonProps) {
  return (
    <Button
      variant="secondary"
      block
      className="provider-button"
      onClick={() => onSelect(provider)}
      disabled={disabled}
    >
      <span className="provider-button__content">
        <span className="provider-button__mark" aria-hidden="true">
          {providerMark(provider.scheme)}
        </span>
        <span className="provider-button__label">
          {label ?? provider.displayName}
        </span>
      </span>
    </Button>
  )
}

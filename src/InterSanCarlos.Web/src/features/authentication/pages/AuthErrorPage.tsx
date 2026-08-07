import { Link, useSearchParams } from 'react-router-dom'
import { StatusMessage } from '@/design-system/components/StatusMessage'
import { Button } from '@/design-system/primitives/Button'
import { useAuth } from '@/shared/auth/useAuth'
import { usePageTitle } from '@/shared/hooks/usePageTitle'
import {
  getAuthErrorMessage,
  getProviderDisplayName,
} from '@/shared/lib/authErrorMessages'

export function AuthErrorPage() {
  usePageTitle('Inter San Carlos | Error de acceso')

  const { status } = useAuth()
  const [searchParams] = useSearchParams()
  const provider = searchParams.get('provider')
  const flow = searchParams.get('flow') === 'link' ? 'link' : 'login'
  const intent = searchParams.get('intent')
  const errorCode = searchParams.get('error')
  const providerName = getProviderDisplayName(provider)
  const message = getAuthErrorMessage(errorCode, providerName, flow)
  const backTarget =
    status === 'authenticated' && flow === 'link'
      ? '/seguridad/proveedores'
      : intent === 'register'
        ? '/registro'
        : '/login'

  return (
    <main className="single-panel-shell">
      <section className="single-panel">
        <p className="section-kicker">Acceso</p>
        <h1 className="single-panel__title">No fue posible completar el acceso</h1>
        <StatusMessage tone="error" message={message} />

        <div className="single-panel__actions">
          <Link to={backTarget} className="text-link">
            Volver
          </Link>
          <Button onClick={() => window.location.assign(backTarget)}>
            Intentar de nuevo
          </Button>
        </div>
      </section>
    </main>
  )
}

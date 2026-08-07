import { useEffect, useEffectEvent, useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { StatusMessage } from '@/design-system/components/StatusMessage'
import { useAuth } from '@/shared/auth/useAuth'
import { usePageTitle } from '@/shared/hooks/usePageTitle'
import { getProviderDisplayName } from '@/shared/lib/authErrorMessages'
import { resolveExternalCallbackDestination } from '@/shared/lib/externalCallback'

export function ExternalCallbackPage() {
  usePageTitle('Inter San Carlos | Validando acceso')

  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const { refresh } = useAuth()
  const [message, setMessage] = useState('Validando autenticacion externa...')
  const refreshAuthentication = useEffectEvent(refresh)

  useEffect(() => {
    let active = true

    async function completeAuthentication() {
      const status = searchParams.get('status')
      const provider = searchParams.get('provider')
      const flow = searchParams.get('flow')
      const intent = searchParams.get('intent')
      const created = searchParams.get('created')

      if (status !== 'success' || !provider) {
        navigate(`/auth/error?${searchParams.toString()}`, { replace: true })
        return
      }

      try {
        await refreshAuthentication()

        if (!active) {
          return
        }

        setMessage(
          flow === 'link'
            ? `${getProviderDisplayName(provider)} vinculado correctamente.`
            : created === 'true'
              ? `Cuenta creada con ${getProviderDisplayName(provider)}.`
              : intent === 'register'
                ? `La cuenta de ${getProviderDisplayName(provider)} ya existia. Iniciamos tu sesion.`
                : `Sesion iniciada con ${getProviderDisplayName(provider)}.`,
        )

        const nextPath = resolveExternalCallbackDestination({
          provider,
          flow,
          intent,
          created,
        })

        window.setTimeout(() => {
          navigate(nextPath, { replace: true })
        }, 900)
      } catch {
        if (!active) {
          return
        }

        navigate(`/auth/error?${searchParams.toString()}`, { replace: true })
      }
    }

    void completeAuthentication()

    return () => {
      active = false
    }
  }, [navigate, searchParams])

  return (
    <main className="single-panel-shell">
      <section className="single-panel">
        <div className="inline-loading" role="status">
          <div className="page-loading__spinner" aria-hidden="true" />
          <span>Procesando acceso...</span>
        </div>
        <StatusMessage tone="info" message={message} />
      </section>
    </main>
  )
}

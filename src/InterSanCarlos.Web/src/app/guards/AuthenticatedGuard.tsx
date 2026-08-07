import type { ReactNode } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import { useAuth } from '@/shared/auth/useAuth'

type AuthenticatedGuardProps = {
  children: ReactNode
}

export function AuthenticatedGuard({
  children,
}: AuthenticatedGuardProps) {
  const { status } = useAuth()
  const location = useLocation()

  if (status === 'loading') {
    return (
      <div className="page-loading" role="status" aria-live="polite">
        <div className="page-loading__spinner" aria-hidden="true" />
        <span>Verificando sesion...</span>
      </div>
    )
  }

  if (status !== 'authenticated') {
    const next = `${location.pathname}${location.search}`
    return <Navigate to={`/login?next=${encodeURIComponent(next)}`} replace />
  }

  return <>{children}</>
}

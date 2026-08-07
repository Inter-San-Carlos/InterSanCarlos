import type { ReactNode } from 'react'
import { Navigate } from 'react-router-dom'
import { useAuth } from '@/shared/auth/useAuth'

type AnonymousOnlyGuardProps = {
  children: ReactNode
}

export function AnonymousOnlyGuard({
  children,
}: AnonymousOnlyGuardProps) {
  const { status } = useAuth()

  if (status === 'loading') {
    return (
      <div className="page-loading" role="status" aria-live="polite">
        <div className="page-loading__spinner" aria-hidden="true" />
        <span>Consultando estado...</span>
      </div>
    )
  }

  if (status === 'authenticated') {
    return <Navigate to="/seguridad" replace />
  }

  return <>{children}</>
}

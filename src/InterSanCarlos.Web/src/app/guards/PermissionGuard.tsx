import type { ReactNode } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import { useAuth } from '@/shared/auth/useAuth'

type PermissionGuardProps = {
  permission: string
  children: ReactNode
}

export function PermissionGuard({
  permission,
  children,
}: PermissionGuardProps) {
  const { status, user } = useAuth()
  const location = useLocation()

  if (status === 'loading') {
    return (
      <div className="page-loading" role="status" aria-live="polite">
        <div className="page-loading__spinner" aria-hidden="true" />
        <span>Validando permisos...</span>
      </div>
    )
  }

  if (status !== 'authenticated') {
    const next = `${location.pathname}${location.search}`
    return <Navigate to={`/login?next=${encodeURIComponent(next)}`} replace />
  }

  if (!user?.permissions.includes(permission)) {
    return <Navigate to="/acceso-denegado" replace />
  }

  return <>{children}</>
}

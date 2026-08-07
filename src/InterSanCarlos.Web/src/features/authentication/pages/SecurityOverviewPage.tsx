import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { SectionHeader } from '@/design-system/components/SectionHeader'
import { StatusMessage } from '@/design-system/components/StatusMessage'
import { Button } from '@/design-system/primitives/Button'
import { SolidSurface } from '@/design-system/primitives/SolidSurface'
import {
  fetchLinkedProviders,
  fetchSessions,
} from '@/features/authentication/api/authApi'
import { SummaryStrip } from '@/features/authentication/components/SummaryStrip'
import { useAuth } from '@/shared/auth/useAuth'
import { usePageTitle } from '@/shared/hooks/usePageTitle'
import { formatDateTime } from '@/shared/lib/date'
import { getEnabledModuleLabels, getRoleLabel } from '@/shared/lib/permissions'
import type { ExternalLogin, UserSession } from '@/shared/types/auth'

export function SecurityOverviewPage() {
  usePageTitle('Inter San Carlos | Mi perfil')

  const { user } = useAuth()
  const [searchParams] = useSearchParams()
  const [linkedProviders, setLinkedProviders] = useState<ExternalLogin[]>([])
  const [sessions, setSessions] = useState<UserSession[]>([])
  const [errorMessage, setErrorMessage] = useState<string | null>(null)

  useEffect(() => {
    let active = true

    async function loadOverview() {
      try {
        const [providers, currentSessions] = await Promise.all([
          fetchLinkedProviders(),
          fetchSessions(),
        ])

        if (!active) {
          return
        }

        setLinkedProviders(providers)
        setSessions(currentSessions)
        setErrorMessage(null)
      } catch (error) {
        if (!active) {
          return
        }

        setErrorMessage(
          error instanceof Error
            ? error.message
            : 'No fue posible cargar el centro de seguridad.',
        )
      }
    }

    void loadOverview()

    return () => {
      active = false
    }
  }, [])

  const provider = searchParams.get('provider')
  const loginStatus = searchParams.get('status')
  const created = searchParams.get('created')
  const accessModules = getEnabledModuleLabels(user?.permissions ?? [])
  const activeSessions = sessions.filter((session) => !session.revokedAtUtc)

  const successMessage =
    loginStatus === 'existing-account' && provider
      ? `Ya existia una cuenta vinculada con ${provider}. Iniciaste sesion sin crear una cuenta nueva.`
      : loginStatus === 'login' && provider
      ? created === 'true'
        ? `Sesion iniciada con ${provider}. Tambien se creo la cuenta publica.`
        : `Sesion iniciada con ${provider}.`
      : null

  return (
    <div className="page-stack">
      <SectionHeader
        kicker="Mi perfil"
        title="Cuenta y seguridad"
        subtitle="Administra tu identidad, proveedores vinculados y sesiones desde un solo lugar."
      />

      {successMessage ? (
        <StatusMessage tone="success" message={successMessage} />
      ) : null}

      {errorMessage ? (
        <StatusMessage tone="error" message={errorMessage} />
      ) : null}

      <SummaryStrip
        label="Cuenta"
        title={user?.fullName ?? 'Usuario autenticado'}
        detail={`Sesion vigente hasta ${formatDateTime(user?.sessionExpiresAtUtc ?? null)}`}
        aside={
          <div className="summary-strip__inline">
            <span className="status-chip is-success">Autenticado</span>
            <span>{user?.email}</span>
          </div>
        }
      />

      <SummaryStrip
        label="Proveedores"
        title={`${linkedProviders.length} proveedor${linkedProviders.length === 1 ? '' : 'es'} vinculado${linkedProviders.length === 1 ? '' : 's'}`}
        detail="Google y Facebook deben administrarse desde esta area."
        aside={
          <Button variant="secondary" onClick={() => window.location.assign('/seguridad/proveedores')}>
            Administrar proveedores
          </Button>
        }
      />

      <SummaryStrip
        label="Sesiones"
        title={`${activeSessions.length} sesion${activeSessions.length === 1 ? '' : 'es'} activa${activeSessions.length === 1 ? '' : 's'}`}
        detail="Revisa actividad, riesgo y vencimiento antes de revocar."
        aside={
          <Button variant="secondary" onClick={() => window.location.assign('/seguridad/sesiones')}>
            Ver sesiones
          </Button>
        }
      />

      <SummaryStrip
        label="Segundo factor"
        title="Autenticacion multifactor"
        detail="Configura o revisa el autenticador y los codigos de recuperacion."
        aside={
          <Button variant="secondary" onClick={() => window.location.assign('/seguridad/mfa')}>
            Administrar MFA
          </Button>
        }
      />

      <SolidSurface as="section" className="surface-block">
        <SectionHeader
          kicker="Perfil"
          title="Acceso habilitado"
          subtitle="La navegacion futura del sistema se construira a partir de estos permisos."
        />

        <div className="surface-block__grid">
          <div>
            <h3 className="surface-block__title">Roles</h3>
            <ul className="chip-list">
              {(user?.roles ?? []).map((role) => (
                <li key={role} className="role-chip">
                  {getRoleLabel(role)}
                </li>
              ))}
            </ul>
          </div>

          <div>
            <h3 className="surface-block__title">Areas habilitadas</h3>
            {accessModules.length > 0 ? (
              <ul className="module-list">
                {accessModules.map((moduleName) => (
                  <li key={moduleName}>{moduleName}</li>
                ))}
              </ul>
            ) : (
              <p className="muted-copy">Sin modulos adicionales visibles.</p>
            )}
          </div>
        </div>

        <div className="surface-block__footer">
          <Link to="/seguridad/proveedores" className="text-link">
            Administrar proveedores
          </Link>
          <Link to="/seguridad/sesiones" className="text-link">
            Revisar sesiones
          </Link>
        </div>
      </SolidSurface>
    </div>
  )
}

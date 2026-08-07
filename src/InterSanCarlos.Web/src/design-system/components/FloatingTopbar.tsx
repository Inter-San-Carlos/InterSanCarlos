import { Link } from 'react-router-dom'
import { GlassDropdown } from '@/design-system/components/GlassDropdown'
import { AppIcon } from '@/design-system/primitives/AppIcon'
import { GlassSurface } from '@/design-system/primitives/GlassSurface'
import type { CurrentUser } from '@/shared/types/auth'

export type BreadcrumbItem = {
  label: string
  to?: string
}

type FloatingTopbarProps = {
  title: string
  breadcrumbs: BreadcrumbItem[]
  user: CurrentUser
  onOpenNavigation: () => void
  onOpenCommands: () => void
  onLogout: () => void
  logoutBusy: boolean
}

function getInitials(fullName: string) {
  return fullName
    .split(' ')
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase())
    .join('')
}

export function FloatingTopbar({
  title,
  breadcrumbs,
  user,
  onOpenNavigation,
  onOpenCommands,
  onLogout,
  logoutBusy,
}: FloatingTopbarProps) {
  return (
    <GlassSurface
      as="header"
      variant="light"
      intensity="medium"
      elevation="small"
      className="app-topbar"
    >
      <button
        type="button"
        className="icon-button app-topbar__menu"
        onClick={onOpenNavigation}
        aria-label="Abrir navegacion"
      >
        <AppIcon name="menu" />
      </button>

      <div className="app-topbar__context">
        <nav aria-label="Ruta actual" className="app-breadcrumbs">
          {breadcrumbs.map((item, index) => (
            <span key={`${item.label}-${index}`}>
              {item.to ? <Link to={item.to}>{item.label}</Link> : item.label}
            </span>
          ))}
        </nav>
        <h1>{title}</h1>
      </div>

      <button
        type="button"
        className="app-command-trigger"
        onClick={onOpenCommands}
        aria-label="Abrir paleta de comandos"
      >
        <AppIcon name="search" size={18} />
        <span>Buscar seccion</span>
        <kbd>Ctrl K</kbd>
      </button>

      <GlassDropdown
        label="Menu de usuario"
        trigger={
          <>
            <span className="app-user-avatar" aria-hidden="true">
              {getInitials(user.fullName) || 'ISC'}
            </span>
            <span className="app-user-summary">
              <strong>{user.fullName}</strong>
              <small>{user.email}</small>
            </span>
          </>
        }
      >
        <div className="app-user-menu__identity">
          <strong>{user.fullName}</strong>
          <span>{user.email}</span>
        </div>
        <Link to="/seguridad" role="menuitem" tabIndex={-1}>
          <AppIcon name="shield" />
          Mi perfil y seguridad
        </Link>
        <div className="app-user-menu__separator" />
        <button
          type="button"
          role="menuitem"
          tabIndex={-1}
          className="is-danger"
          onClick={onLogout}
          disabled={logoutBusy}
        >
          <AppIcon name="logout" />
          {logoutBusy ? 'Cerrando sesion...' : 'Cerrar sesion'}
        </button>
      </GlassDropdown>
    </GlassSurface>
  )
}

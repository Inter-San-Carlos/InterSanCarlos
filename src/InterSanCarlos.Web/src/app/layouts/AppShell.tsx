import { useEffect, useState } from 'react'
import { Outlet, useLocation, useNavigate } from 'react-router-dom'
import {
  getNavigationItem,
  getVisibleNavigationItems,
} from '@/app/navigation/navigation'
import { FloatingTopbar } from '@/design-system/components/FloatingTopbar'
import {
  GlassCommandPalette,
  type CommandPaletteItem,
} from '@/design-system/components/GlassCommandPalette'
import { GlassSidebar } from '@/design-system/components/GlassSidebar'
import { useAuth } from '@/shared/auth/useAuth'

export function AppShell() {
  const navigate = useNavigate()
  const location = useLocation()
  const { logout, user } = useAuth()
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false)
  const [mobileNavigationOpen, setMobileNavigationOpen] = useState(false)
  const [commandPaletteOpen, setCommandPaletteOpen] = useState(false)
  const [logoutBusy, setLogoutBusy] = useState(false)
  const [logoutError, setLogoutError] = useState<string | null>(null)

  const navigationItems = getVisibleNavigationItems(user?.permissions ?? [])
  const currentItem = getNavigationItem(location.pathname) ?? navigationItems[0]
  const pageTitle = currentItem?.label ?? 'Mi perfil'
  const breadcrumbs =
    location.pathname === '/seguridad'
      ? [{ label: 'Mi perfil' }]
      : [
          { label: 'Mi perfil', to: '/seguridad' },
          { label: pageTitle },
        ]

  const commandItems: CommandPaletteItem[] = navigationItems.map((item) => ({
    id: item.id,
    label: item.label,
    description: item.description,
    icon: item.icon,
    keywords: item.keywords,
    onSelect: () => navigate(item.to),
  }))

  useEffect(() => {
    function handleKeyDown(event: KeyboardEvent) {
      if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k') {
        event.preventDefault()
        setCommandPaletteOpen(true)
      }
    }

    document.addEventListener('keydown', handleKeyDown)
    return () => document.removeEventListener('keydown', handleKeyDown)
  }, [])

  async function handleLogout() {
    try {
      setLogoutBusy(true)
      setLogoutError(null)
      await logout()
      navigate('/login?status=logged-out', { replace: true })
    } catch (error) {
      setLogoutError(
        error instanceof Error
          ? error.message
          : 'No fue posible cerrar la sesion.',
      )
    } finally {
      setLogoutBusy(false)
    }
  }

  if (!user) {
    return null
  }

  return (
    <div
      className={
        sidebarCollapsed ? 'app-shell is-sidebar-collapsed' : 'app-shell'
      }
    >
      <GlassSidebar
        items={navigationItems}
        collapsed={sidebarCollapsed}
        mobileOpen={mobileNavigationOpen}
        onToggleCollapsed={() => setSidebarCollapsed((current) => !current)}
        onCloseMobile={() => setMobileNavigationOpen(false)}
      />

      <div className="app-shell__main">
        <FloatingTopbar
          title={pageTitle}
          breadcrumbs={breadcrumbs}
          user={user}
          onOpenNavigation={() => setMobileNavigationOpen(true)}
          onOpenCommands={() => setCommandPaletteOpen(true)}
          onLogout={() => void handleLogout()}
          logoutBusy={logoutBusy}
        />

        <main className="app-content" id="main-content">
          {logoutError ? (
            <div className="status-message status-message--error" role="alert">
              {logoutError}
            </div>
          ) : null}
          <Outlet />
        </main>
      </div>

      <GlassCommandPalette
        open={commandPaletteOpen}
        onClose={() => setCommandPaletteOpen(false)}
        items={commandItems}
      />
    </div>
  )
}

import { useEffect, useRef } from 'react'
import { createPortal } from 'react-dom'
import { NavLink } from 'react-router-dom'
import type { NavigationItem } from '@/app/navigation/navigation'
import { Backdrop } from '@/design-system/components/Backdrop'
import { BrandShield } from '@/design-system/components/BrandShield'
import { AppIcon } from '@/design-system/primitives/AppIcon'

type GlassSidebarProps = {
  items: NavigationItem[]
  collapsed: boolean
  mobileOpen: boolean
  onToggleCollapsed: () => void
  onCloseMobile: () => void
}

function getFocusableElements(container: HTMLElement) {
  return Array.from(
    container.querySelectorAll<HTMLElement>(
      'a[href], button:not([disabled]), [tabindex]:not([tabindex="-1"])',
    ),
  )
}

function SidebarContent({
  items,
  collapsed,
  mobile,
  onCloseMobile,
  onToggleCollapsed,
}: {
  items: NavigationItem[]
  collapsed: boolean
  mobile: boolean
  onCloseMobile: () => void
  onToggleCollapsed: () => void
}) {
  return (
    <>
      <div className="app-sidebar__brand">
        <div className="app-sidebar__shield">
          <BrandShield variant="dark" />
        </div>
        {!collapsed ? (
          <div className="app-sidebar__brand-copy">
            <strong>Inter San Carlos</strong>
            <span>Gestion deportiva</span>
          </div>
        ) : null}
        {mobile ? (
          <button
            type="button"
            className="icon-button app-sidebar__close"
            onClick={onCloseMobile}
            aria-label="Cerrar navegacion"
            data-autofocus
          >
            <AppIcon name="close" />
          </button>
        ) : null}
      </div>

      <div className="app-sidebar__section-label" aria-hidden={collapsed}>
        {!collapsed ? 'Centro de seguridad' : null}
      </div>
      <nav className="app-sidebar__nav" aria-label="Navegacion principal">
        {items.map((item) => (
          <NavLink
            key={item.id}
            to={item.to}
            end={item.to === '/seguridad'}
            aria-label={item.label}
            title={collapsed ? item.label : undefined}
            className={({ isActive }) =>
              isActive
                ? 'app-sidebar__link is-active'
                : 'app-sidebar__link'
            }
            onClick={mobile ? onCloseMobile : undefined}
          >
            <AppIcon name={item.icon} />
            {!collapsed ? <span>{item.label}</span> : null}
          </NavLink>
        ))}
      </nav>

      {!mobile ? (
        <button
          type="button"
          className="app-sidebar__collapse"
          aria-expanded={!collapsed}
          onClick={onToggleCollapsed}
        >
          <AppIcon
            name="chevron-left"
            className={collapsed ? 'is-reversed' : undefined}
          />
          {!collapsed ? <span>Contraer menu</span> : null}
        </button>
      ) : null}
    </>
  )
}

export function GlassSidebar({
  items,
  collapsed,
  mobileOpen,
  onToggleCollapsed,
  onCloseMobile,
}: GlassSidebarProps) {
  const drawerRef = useRef<HTMLElement>(null)

  useEffect(() => {
    if (!mobileOpen) {
      return
    }

    const previousFocus = document.activeElement as HTMLElement | null
    const previousOverflow = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    drawerRef.current?.querySelector<HTMLElement>('[data-autofocus]')?.focus()

    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape') {
        event.preventDefault()
        onCloseMobile()
        return
      }

      if (event.key !== 'Tab' || !drawerRef.current) {
        return
      }

      const focusable = getFocusableElements(drawerRef.current)
      const first = focusable[0]
      const last = focusable[focusable.length - 1]

      if (event.shiftKey && document.activeElement === first) {
        event.preventDefault()
        last?.focus()
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault()
        first?.focus()
      }
    }

    document.addEventListener('keydown', handleKeyDown)

    return () => {
      document.body.style.overflow = previousOverflow
      document.removeEventListener('keydown', handleKeyDown)
      previousFocus?.focus()
    }
  }, [mobileOpen, onCloseMobile])

  return (
    <>
      <aside
        className={
          collapsed
            ? 'app-sidebar app-sidebar--desktop is-collapsed'
            : 'app-sidebar app-sidebar--desktop'
        }
      >
        <SidebarContent
          items={items}
          collapsed={collapsed}
          mobile={false}
          onCloseMobile={onCloseMobile}
          onToggleCollapsed={onToggleCollapsed}
        />
      </aside>

      {mobileOpen
        ? createPortal(
            <div className="mobile-drawer-layer">
              <Backdrop onDismiss={onCloseMobile} />
              <aside
                ref={drawerRef}
                className="app-sidebar app-sidebar--mobile"
                role="dialog"
                aria-modal="true"
                aria-label="Navegacion principal"
              >
                <SidebarContent
                  items={items}
                  collapsed={false}
                  mobile
                  onCloseMobile={onCloseMobile}
                  onToggleCollapsed={onToggleCollapsed}
                />
              </aside>
            </div>,
            document.body,
          )
        : null}
    </>
  )
}

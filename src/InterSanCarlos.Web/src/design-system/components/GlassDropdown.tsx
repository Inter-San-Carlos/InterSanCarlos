import { useEffect, useRef, useState, type ReactNode } from 'react'
import { AppIcon } from '@/design-system/primitives/AppIcon'
import { GlassSurface } from '@/design-system/primitives/GlassSurface'

type GlassDropdownProps = {
  label: string
  trigger: ReactNode
  children: ReactNode
  align?: 'start' | 'end'
}

function getMenuItems(container: HTMLElement | null) {
  return container
    ? Array.from(container.querySelectorAll<HTMLElement>('[role="menuitem"]'))
    : []
}

export function GlassDropdown({
  label,
  trigger,
  children,
  align = 'end',
}: GlassDropdownProps) {
  const [open, setOpen] = useState(false)
  const rootRef = useRef<HTMLDivElement>(null)
  const triggerRef = useRef<HTMLButtonElement>(null)
  const menuRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (!open) {
      return
    }

    getMenuItems(menuRef.current)[0]?.focus()

    function handlePointerDown(event: MouseEvent) {
      if (!rootRef.current?.contains(event.target as Node)) {
        setOpen(false)
      }
    }

    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape') {
        event.preventDefault()
        setOpen(false)
        triggerRef.current?.focus()
        return
      }

      if (event.key !== 'ArrowDown' && event.key !== 'ArrowUp') {
        return
      }

      const items = getMenuItems(menuRef.current)
      const currentIndex = items.indexOf(document.activeElement as HTMLElement)
      const nextIndex =
        event.key === 'ArrowDown'
          ? (currentIndex + 1) % items.length
          : (currentIndex - 1 + items.length) % items.length

      if (items[nextIndex]) {
        event.preventDefault()
        items[nextIndex].focus()
      }
    }

    document.addEventListener('mousedown', handlePointerDown)
    document.addEventListener('keydown', handleKeyDown)

    return () => {
      document.removeEventListener('mousedown', handlePointerDown)
      document.removeEventListener('keydown', handleKeyDown)
    }
  }, [open])

  return (
    <div className="glass-dropdown" ref={rootRef}>
      <button
        type="button"
        className="glass-dropdown__trigger"
        ref={triggerRef}
        aria-haspopup="menu"
        aria-expanded={open}
        aria-label={label}
        onClick={() => setOpen((current) => !current)}
      >
        {trigger}
        <AppIcon name="chevron-down" size={16} />
      </button>

      {open ? (
        <GlassSurface
          variant="light"
          intensity="strong"
          elevation="medium"
          className={`glass-dropdown__menu glass-dropdown__menu--${align}`}
        >
          <div
            role="menu"
            aria-label={label}
            ref={menuRef}
            onClick={(event) => {
              if ((event.target as HTMLElement).closest('[role="menuitem"]')) {
                setOpen(false)
              }
            }}
          >
            {children}
          </div>
        </GlassSurface>
      ) : null}
    </div>
  )
}

import { useEffect, useId, useRef, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { AppIcon } from '@/design-system/primitives/AppIcon'
import { GlassSurface, type GlassVariant } from '@/design-system/primitives/GlassSurface'
import { Backdrop } from '@/design-system/components/Backdrop'

type GlassModalProps = {
  open: boolean
  onClose: () => void
  title: string
  children: ReactNode
  variant?: GlassVariant
  className?: string
  size?: 'default' | 'wide'
}

function getFocusableElements(container: HTMLElement) {
  return Array.from(
    container.querySelectorAll<HTMLElement>(
      'a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])',
    ),
  )
}

export function GlassModal({
  open,
  onClose,
  title,
  children,
  variant = 'light',
  className,
  size = 'default',
}: GlassModalProps) {
  const titleId = useId()
  const dialogRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (!open) {
      return
    }

    const previousFocus = document.activeElement as HTMLElement | null
    const previousOverflow = document.body.style.overflow
    document.body.style.overflow = 'hidden'

    const dialog = dialogRef.current
    const initialFocus =
      dialog?.querySelector<HTMLElement>('[data-autofocus]') ??
      getFocusableElements(dialog ?? document.body)[0]
    initialFocus?.focus()

    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape') {
        event.preventDefault()
        onClose()
        return
      }

      if (event.key !== 'Tab' || !dialog) {
        return
      }

      const focusable = getFocusableElements(dialog)
      if (focusable.length === 0) {
        event.preventDefault()
        return
      }

      const first = focusable[0]
      const last = focusable[focusable.length - 1]

      if (event.shiftKey && document.activeElement === first) {
        event.preventDefault()
        last.focus()
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault()
        first.focus()
      }
    }

    document.addEventListener('keydown', handleKeyDown)

    return () => {
      document.body.style.overflow = previousOverflow
      document.removeEventListener('keydown', handleKeyDown)
      previousFocus?.focus()
    }
  }, [onClose, open])

  if (!open) {
    return null
  }

  return createPortal(
    <div className="glass-modal-layer">
      <Backdrop onDismiss={onClose} />
      <div
        className={`glass-modal-frame glass-modal-frame--${size}`}
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        ref={dialogRef}
      >
        <GlassSurface
          variant={variant}
          intensity="strong"
          elevation="medium"
          className={['glass-modal', className ?? ''].filter(Boolean).join(' ')}
        >
          <div className="glass-modal__header">
            <h2 id={titleId}>{title}</h2>
            <button
              type="button"
              className="icon-button"
              onClick={onClose}
              aria-label="Cerrar"
            >
              <AppIcon name="close" />
            </button>
          </div>
          {children}
        </GlassSurface>
      </div>
    </div>,
    document.body,
  )
}

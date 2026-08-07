type BackdropProps = {
  onDismiss?: () => void
  className?: string
}

export function Backdrop({ onDismiss, className }: BackdropProps) {
  return (
    <div
      className={['app-backdrop', className ?? ''].filter(Boolean).join(' ')}
      aria-hidden="true"
      onMouseDown={onDismiss}
    />
  )
}

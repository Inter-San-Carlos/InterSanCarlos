type StatusMessageProps = {
  tone?: 'info' | 'success' | 'error'
  message: string
}

export function StatusMessage({
  tone = 'info',
  message,
}: StatusMessageProps) {
  return (
    <div
      className={`status-message status-message--${tone}`}
      role={tone === 'error' ? 'alert' : 'status'}
    >
      {message}
    </div>
  )
}

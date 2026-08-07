export type AppIconName =
  | 'menu'
  | 'close'
  | 'dashboard'
  | 'shield'
  | 'providers'
  | 'sessions'
  | 'search'
  | 'user'
  | 'logout'
  | 'chevron-down'
  | 'chevron-left'
  | 'check'

type AppIconProps = {
  name: AppIconName
  size?: number
  className?: string
}

export function AppIcon({ name, size = 20, className }: AppIconProps) {
  const paths: Record<AppIconName, React.ReactNode> = {
    menu: <path d="M4 7h16M4 12h16M4 17h16" />,
    close: <path d="m6 6 12 12M18 6 6 18" />,
    dashboard: (
      <>
        <rect x="4" y="4" width="6" height="6" rx="1" />
        <rect x="14" y="4" width="6" height="6" rx="1" />
        <rect x="4" y="14" width="6" height="6" rx="1" />
        <rect x="14" y="14" width="6" height="6" rx="1" />
      </>
    ),
    shield: <path d="M12 3 5 6v5c0 4.4 2.9 8.3 7 10 4.1-1.7 7-5.6 7-10V6l-7-3Zm-3 9 2 2 4-4" />,
    providers: (
      <>
        <path d="M9.5 14.5 14.5 9.5" />
        <path d="m7.5 17.5-1 1a3.5 3.5 0 0 1-5-5l4-4a3.5 3.5 0 0 1 5 0" />
        <path d="m16.5 6.5 1-1a3.5 3.5 0 0 1 5 5l-4 4a3.5 3.5 0 0 1-5 0" transform="translate(-1 -1)" />
      </>
    ),
    sessions: (
      <>
        <rect x="3" y="5" width="18" height="12" rx="2" />
        <path d="M9 21h6M12 17v4" />
      </>
    ),
    search: (
      <>
        <circle cx="11" cy="11" r="7" />
        <path d="m16 16 4 4" />
      </>
    ),
    user: (
      <>
        <circle cx="12" cy="8" r="4" />
        <path d="M4.5 21a7.5 7.5 0 0 1 15 0" />
      </>
    ),
    logout: (
      <>
        <path d="M10 5H5v14h5M14 8l4 4-4 4M8 12h10" />
      </>
    ),
    'chevron-down': <path d="m7 10 5 5 5-5" />,
    'chevron-left': <path d="m15 18-6-6 6-6" />,
    check: <path d="m5 12 4 4L19 6" />,
  }

  return (
    <svg
      aria-hidden="true"
      className={className}
      width={size}
      height={size}
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.8"
      strokeLinecap="round"
      strokeLinejoin="round"
    >
      {paths[name]}
    </svg>
  )
}

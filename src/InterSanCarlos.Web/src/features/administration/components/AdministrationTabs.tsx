export type AdministrationView = 'users' | 'roles' | 'audit'

type AdministrationTabsProps = {
  activeView: AdministrationView
  views: Array<{
    id: AdministrationView
    label: string
    detail: string
    count?: number
  }>
  onChange: (view: AdministrationView) => void
}

export function AdministrationTabs({
  activeView,
  views,
  onChange,
}: AdministrationTabsProps) {
  return (
    <nav className="ops-workspace-tabs" aria-label="Areas de administracion">
      {views.map((view) => (
        <button
          type="button"
          key={view.id}
          className={activeView === view.id ? 'is-active' : undefined}
          aria-current={activeView === view.id ? 'page' : undefined}
          onClick={() => onChange(view.id)}
        >
          <span>
            <strong>{view.label}</strong>
            <small>{view.detail}</small>
          </span>
          {view.count !== undefined ? <b>{view.count}</b> : null}
        </button>
      ))}
    </nav>
  )
}

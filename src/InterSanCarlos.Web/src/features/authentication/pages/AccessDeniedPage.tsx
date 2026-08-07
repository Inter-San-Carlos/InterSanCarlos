import { Link } from 'react-router-dom'
import { Button } from '@/design-system/primitives/Button'
import { usePageTitle } from '@/shared/hooks/usePageTitle'

export function AccessDeniedPage() {
  usePageTitle('Inter San Carlos | Acceso denegado')

  return (
    <main className="single-panel-shell">
      <section className="single-panel">
        <p className="section-kicker">Permisos</p>
        <h1 className="single-panel__title">Acceso denegado</h1>
        <p className="single-panel__copy">
          Tu cuenta no tiene autorizacion para ver esta seccion.
        </p>

        <div className="single-panel__actions">
          <Link to="/seguridad" className="text-link">
            Volver a seguridad
          </Link>
          <Button onClick={() => window.location.assign('/seguridad')}>
            Ir al inicio autenticado
          </Button>
        </div>
      </section>
    </main>
  )
}

import { useNavigate, useSearchParams } from 'react-router-dom'
import { Button } from '@/design-system/primitives/Button'
import { GlassSurface } from '@/design-system/primitives/GlassSurface'
import { AuthHero } from '@/features/authentication/components/AuthHero'
import { useAuth } from '@/shared/auth/useAuth'
import { usePageTitle } from '@/shared/hooks/usePageTitle'
import { getProviderDisplayName } from '@/shared/lib/authErrorMessages'
import { getRoleLabel } from '@/shared/lib/permissions'

export function CompleteProfilePage() {
  usePageTitle('Inter San Carlos | Cuenta creada')

  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const { user } = useAuth()
  const provider = getProviderDisplayName(searchParams.get('provider'))

  return (
    <main className="auth-frame">
      <AuthHero />

      <section className="auth-panel" aria-labelledby="account-created-title">
        <GlassSurface
          intensity="strong"
          elevation="medium"
          className="auth-card auth-card--onboarding"
        >
          <div className="auth-card__header">
            <p className="section-kicker">Cuenta creada</p>
            <h2 id="account-created-title" className="auth-card__title">
              Tu acceso est&aacute; listo
            </h2>
            <p className="auth-card__subtitle">
              {provider} qued&oacute; vinculado a tu cuenta de Inter San Carlos.
            </p>
          </div>

          <dl className="account-summary">
            <div>
              <dt>Nombre</dt>
              <dd>{user?.fullName ?? 'Usuario registrado'}</dd>
            </div>
            <div>
              <dt>Correo</dt>
              <dd>{user?.email ?? 'Correo validado por el proveedor'}</dd>
            </div>
            <div>
              <dt>Rol inicial</dt>
              <dd>
                {(user?.roles ?? []).map(getRoleLabel).join(', ') ||
                  'Aficionado'}
              </dd>
            </div>
          </dl>

          <p className="auth-card__privacy">
            La edici&oacute;n completa del perfil se habilitar&aacute; en el
            siguiente bloque de registro.
          </p>

          <Button block onClick={() => navigate('/seguridad', { replace: true })}>
            Continuar
          </Button>
        </GlassSurface>
      </section>
    </main>
  )
}

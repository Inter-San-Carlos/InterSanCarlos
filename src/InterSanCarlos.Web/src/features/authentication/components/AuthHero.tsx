import { BrandShield } from '@/design-system/components/BrandShield'
import { GlassSurface } from '@/design-system/primitives/GlassSurface'

export function AuthHero() {
  return (
    <section className="auth-brand" aria-labelledby="auth-brand-title">
      <GlassSurface
        variant="dark"
        intensity="medium"
        elevation="medium"
        className="auth-brand__plaque"
      >
        <BrandShield className="brand-shield--hero" />
      </GlassSurface>

      <div className="auth-brand__copy">
        <p className="section-kicker section-kicker--light">Inter San Carlos</p>
        <h1 id="auth-brand-title" className="auth-brand__title">
          Gestion deportiva y administrativa
        </h1>
        <p className="auth-brand__text">
          Acceso institucional para operaciones del club.
        </p>
      </div>
    </section>
  )
}

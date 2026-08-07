type SectionHeaderProps = {
  kicker?: string
  title: string
  subtitle?: string
}

export function SectionHeader({
  kicker,
  title,
  subtitle,
}: SectionHeaderProps) {
  return (
    <header className="section-header">
      {kicker ? <p className="section-kicker">{kicker}</p> : null}
      <h2 className="section-header__title">{title}</h2>
      {subtitle ? <p className="section-header__subtitle">{subtitle}</p> : null}
    </header>
  )
}

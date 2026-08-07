import type { ReactNode } from 'react'
import { GlassSurface } from '@/design-system/primitives/GlassSurface'

type SummaryStripProps = {
  label: string
  title: string
  detail: string
  aside?: ReactNode
}

export function SummaryStrip({
  label,
  title,
  detail,
  aside,
}: SummaryStripProps) {
  return (
    <GlassSurface
      as="section"
      variant="light"
      intensity="medium"
      elevation="small"
      className="summary-strip"
    >
      <div>
        <p className="summary-strip__label">{label}</p>
        <h3 className="summary-strip__title">{title}</h3>
        <p className="summary-strip__detail">{detail}</p>
      </div>
      {aside ? <div className="summary-strip__aside">{aside}</div> : null}
    </GlassSurface>
  )
}

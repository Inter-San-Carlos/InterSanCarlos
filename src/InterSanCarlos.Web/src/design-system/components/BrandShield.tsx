import shieldDark from '@/assets/brand/shield-green.jpeg'
import shieldLight from '@/assets/brand/shield-normal.jpeg'
import shieldMono from '@/assets/brand/shield-monochrome.jpeg'

type BrandShieldProps = {
  variant?: 'light' | 'dark' | 'mono'
  className?: string
}

export function BrandShield({
  variant = 'light',
  className,
}: BrandShieldProps) {
  const src =
    variant === 'dark'
      ? shieldDark
      : variant === 'mono'
        ? shieldMono
        : shieldLight

  return (
    <img
      src={src}
      alt="Escudo Inter San Carlos"
      className={['brand-shield', className ?? ''].filter(Boolean).join(' ')}
    />
  )
}

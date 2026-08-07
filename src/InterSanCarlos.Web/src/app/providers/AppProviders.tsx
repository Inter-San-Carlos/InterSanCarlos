import type { ReactNode } from 'react'
import { AuthProvider } from '@/shared/auth/AuthContext'

type AppProvidersProps = {
  children: ReactNode
}

export function AppProviders({ children }: AppProvidersProps) {
  return <AuthProvider>{children}</AuthProvider>
}

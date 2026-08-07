import { createContext } from 'react'
import type { CurrentUser } from '@/shared/types/auth'

export type AuthStatus = 'loading' | 'authenticated' | 'anonymous'

export type AuthContextValue = {
  status: AuthStatus
  user: CurrentUser | null
  error: string | null
  refresh: () => Promise<CurrentUser | null>
  logout: () => Promise<void>
}

export const AuthContext = createContext<AuthContextValue | undefined>(undefined)

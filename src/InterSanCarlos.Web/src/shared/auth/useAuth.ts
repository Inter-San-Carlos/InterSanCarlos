import { useContext } from 'react'
import { AuthContext } from '@/shared/auth/authState'

export function useAuth() {
  const context = useContext(AuthContext)

  if (!context) {
    throw new Error('useAuth debe usarse dentro de AuthProvider.')
  }

  return context
}

import {
  useEffect,
  useState,
  type ReactNode,
} from 'react'
import {
  fetchCurrentUser,
  getErrorMessage,
  logoutCurrentUser,
} from '@/features/authentication/api/authApi'
import { ApiError } from '@/shared/api/http'
import { AuthContext, type AuthStatus } from '@/shared/auth/authState'
import type { CurrentUser } from '@/shared/types/auth'

type AuthProviderProps = {
  children: ReactNode
}

export function AuthProvider({ children }: AuthProviderProps) {
  const [status, setStatus] = useState<AuthStatus>('loading')
  const [user, setUser] = useState<CurrentUser | null>(null)
  const [error, setError] = useState<string | null>(null)

  async function refresh() {
    try {
      const currentUser = await fetchCurrentUser()
      setUser(currentUser)
      setStatus('authenticated')
      setError(null)
      return currentUser
    } catch (requestError) {
      if (requestError instanceof ApiError && requestError.status === 401) {
        setUser(null)
        setStatus('anonymous')
        setError(null)
        return null
      }

      setUser(null)
      setStatus('anonymous')
      setError(
        getErrorMessage(
          requestError,
          'No fue posible verificar el estado de la sesion.',
        ),
      )
      return null
    }
  }

  async function logout() {
    await logoutCurrentUser()
    setUser(null)
    setStatus('anonymous')
    setError(null)
  }

  useEffect(() => {
    void refresh()
  }, [])

  return (
    <AuthContext.Provider
      value={{
        status,
        user,
        error,
        refresh,
        logout,
      }}
    >
      {children}
    </AuthContext.Provider>
  )
}

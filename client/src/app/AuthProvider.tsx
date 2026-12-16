import { useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { useNavigate } from 'react-router-dom'
import { getCurrentUserApi, loginApi } from '../features/auth/api'
import type { CurrentUserResponse, LoginRequest } from '../features/auth/types'
import {
  clearAccessToken,
  getAccessToken,
  setAccessToken,
  setUnauthorizedListener,
} from '../shared/api/tokenStorage'
import type { KskRole } from '../shared/constants/domain'
import { AuthContext, type AuthContextValue } from './useAuth'

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<CurrentUserResponse | null>(null)
  const [isInitializing, setIsInitializing] = useState<boolean>(() => Boolean(getAccessToken()))
  const navigate = useNavigate()
  const qc = useQueryClient()

  const clearSession = useCallback(() => {
    clearAccessToken()
    setUser(null)
    qc.clear()
  }, [qc])

  useEffect(() => {
    setUnauthorizedListener(() => {
      clearSession()
      navigate('/login', { replace: true })
    })
    return () => {
      setUnauthorizedListener(null)
    }
  }, [clearSession, navigate])

  const refreshProfile = useCallback(async () => {
    const token = getAccessToken()
    if (!token) {
      setUser(null)
      setIsInitializing(false)
      return
    }

    try {
      const currentUser = await getCurrentUserApi()
      setUser(currentUser)
    } catch {
      clearAccessToken()
      setUser(null)
    } finally {
      setIsInitializing(false)
    }
  }, [])

  useEffect(() => {
    const token = getAccessToken()
    if (!token) {
      return
    }

    let cancelled = false
    getCurrentUserApi()
      .then((currentUser) => {
        if (!cancelled) {
          setUser(currentUser)
        }
      })
      .catch(() => {
        if (!cancelled) {
          clearAccessToken()
          setUser(null)
        }
      })
      .finally(() => {
        if (!cancelled) {
          setIsInitializing(false)
        }
      })

    return () => {
      cancelled = true
    }
  }, [])

  const login = useCallback(
    async (payload: LoginRequest): Promise<CurrentUserResponse> => {
      const response = await loginApi(payload)
      setAccessToken(response.accessToken)
      setUser(response.user)
      qc.clear()
      return response.user
    },
    [qc],
  )

  const logout = useCallback(() => {
    clearSession()
    navigate('/login', { replace: true })
  }, [clearSession, navigate])

  const roles = useMemo(() => user?.roles ?? [], [user])
  const practitioner = user?.practitioner ?? null
  const authorizedLeafSpecialties = useMemo(
    () => practitioner?.authorizedLeafSpecialties ?? [],
    [practitioner],
  )

  const hasRole = useCallback((role: KskRole) => roles.includes(role), [roles])

  const hasAnyRole = useCallback(
    (allowedRoles: readonly KskRole[]) => allowedRoles.some((r) => roles.includes(r)),
    [roles],
  )

  const isAdmin = useMemo(() => roles.includes('ADMIN'), [roles])

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      roles,
      practitioner,
      authorizedLeafSpecialties,
      isAuthenticated: Boolean(user),
      isInitializing,
      isAdmin,
      hasRole,
      hasAnyRole,
      login,
      logout,
      refreshProfile,
    }),
    [
      user,
      roles,
      practitioner,
      authorizedLeafSpecialties,
      isInitializing,
      isAdmin,
      hasRole,
      hasAnyRole,
      login,
      logout,
      refreshProfile,
    ],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

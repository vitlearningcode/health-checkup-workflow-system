import { createContext, useContext } from 'react'
import type {
  AuthorizedLeafSpecialtyDto,
  CurrentUserResponse,
  LoginRequest,
  PractitionerProfileDto,
} from '../features/auth/types'
import type { KskRole } from '../shared/constants/domain'

export interface AuthContextValue {
  user: CurrentUserResponse | null
  roles: readonly string[]
  practitioner: PractitionerProfileDto | null
  authorizedLeafSpecialties: readonly AuthorizedLeafSpecialtyDto[]
  isAuthenticated: boolean
  isInitializing: boolean
  isAdmin: boolean
  hasRole: (role: KskRole) => boolean
  hasAnyRole: (allowedRoles: readonly KskRole[]) => boolean
  login: (payload: LoginRequest) => Promise<CurrentUserResponse>
  logout: () => void
  refreshProfile: () => Promise<void>
}

export const AuthContext = createContext<AuthContextValue | null>(null)

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext)
  if (!ctx) {
    throw new Error('useAuth must be used within AuthProvider')
  }
  return ctx
}

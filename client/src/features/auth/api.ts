import { apiClient } from '../../shared/api/apiClient'
import type { CurrentUserResponse, LoginRequest, LoginResponse } from './types'

export async function loginApi(payload: LoginRequest): Promise<LoginResponse> {
  const response = await apiClient.post<LoginResponse>('/api/v1/auth/login', payload)
  return response.data
}

export async function getCurrentUserApi(): Promise<CurrentUserResponse> {
  const response = await apiClient.get<CurrentUserResponse>('/api/v1/auth/me')
  return response.data
}

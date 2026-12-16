import { apiClient } from '../../shared/api/apiClient'
import type {
  AssignPractitionerSpecialtyRequest,
  CreateUserRequest,
  ListPractitionersParams,
  ListSpecialtiesParams,
  ListUsersParams,
  PractitionerDto,
  PractitionerSpecialtyAssignmentDto,
  SpecialtyDto,
  UpdateSpecialtyPriceRequest,
  UpdateUserStatusRequest,
  UpsertPractitionerRequest,
  UpsertSpecialtyRequest,
  UserAccountDto,
} from './types'

export async function listUsersApi(params?: ListUsersParams): Promise<UserAccountDto[]> {
  const response = await apiClient.get<UserAccountDto[]>('/api/v1/users', { params })
  return response.data
}

export async function createUserApi(payload: CreateUserRequest): Promise<UserAccountDto> {
  const response = await apiClient.post<UserAccountDto>('/api/v1/users', payload)
  return response.data
}

export async function updateUserStatusApi(
  id: string,
  payload: UpdateUserStatusRequest,
): Promise<UserAccountDto> {
  const response = await apiClient.patch<UserAccountDto>(`/api/v1/users/${id}/status`, payload)
  return response.data
}

export async function listPractitionersApi(
  params?: ListPractitionersParams,
): Promise<PractitionerDto[]> {
  const response = await apiClient.get<PractitionerDto[]>('/api/v1/practitioners', { params })
  return response.data
}

export async function createPractitionerApi(
  payload: UpsertPractitionerRequest,
): Promise<PractitionerDto> {
  const response = await apiClient.post<PractitionerDto>('/api/v1/practitioners', payload)
  return response.data
}

export async function updatePractitionerApi(
  id: string,
  payload: UpsertPractitionerRequest,
): Promise<PractitionerDto> {
  const response = await apiClient.put<PractitionerDto>(`/api/v1/practitioners/${id}`, payload)
  return response.data
}

export async function listPractitionerSpecialtiesApi(
  practitionerId: string,
): Promise<PractitionerSpecialtyAssignmentDto[]> {
  const response = await apiClient.get<PractitionerSpecialtyAssignmentDto[]>(
    `/api/v1/practitioners/${practitionerId}/specialties`,
  )
  return response.data
}

export async function assignPractitionerSpecialtyApi(
  practitionerId: string,
  payload: AssignPractitionerSpecialtyRequest,
): Promise<PractitionerSpecialtyAssignmentDto> {
  const response = await apiClient.post<PractitionerSpecialtyAssignmentDto>(
    `/api/v1/practitioners/${practitionerId}/specialties`,
    payload,
  )
  return response.data
}

export async function removePractitionerSpecialtyApi(
  practitionerId: string,
  assignmentId: string,
): Promise<void> {
  await apiClient.delete(`/api/v1/practitioners/${practitionerId}/specialties/${assignmentId}`)
}

export async function listSpecialtiesApi(
  params?: ListSpecialtiesParams,
): Promise<SpecialtyDto[]> {
  const response = await apiClient.get<SpecialtyDto[]>('/api/v1/specialties', { params })
  return response.data
}

export async function createSpecialtyApi(payload: UpsertSpecialtyRequest): Promise<SpecialtyDto> {
  const response = await apiClient.post<SpecialtyDto>('/api/v1/specialties', payload)
  return response.data
}

export async function updateSpecialtyApi(
  id: string,
  payload: UpsertSpecialtyRequest,
): Promise<SpecialtyDto> {
  const response = await apiClient.put<SpecialtyDto>(`/api/v1/specialties/${id}`, payload)
  return response.data
}

export async function updateSpecialtyPriceApi(
  id: string,
  payload: UpdateSpecialtyPriceRequest,
): Promise<SpecialtyDto> {
  const response = await apiClient.patch<SpecialtyDto>(
    `/api/v1/specialties/${id}/price`,
    payload,
  )
  return response.data
}

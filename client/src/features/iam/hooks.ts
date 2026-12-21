import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  assignPractitionerSpecialtyApi,
  createPractitionerApi,
  createSpecialtyApi,
  createUserApi,
  listPractitionerSpecialtiesApi,
  listPractitionersApi,
  listSpecialtiesApi,
  listUsersApi,
  removePractitionerSpecialtyApi,
  updatePractitionerApi,
  updateSpecialtyApi,
  updateSpecialtyPriceApi,
  updateUserStatusApi,
} from './api'
import type {
  AssignPractitionerSpecialtyRequest,
  CreateUserRequest,
  ListPractitionersParams,
  ListSpecialtiesParams,
  ListUsersParams,
  UpdateSpecialtyPriceRequest,
  UpdateUserStatusRequest,
  UpsertPractitionerRequest,
  UpsertSpecialtyRequest,
} from './types'

export const iamKeys = {
  usersAll: ['iam', 'users'] as const,
  usersList: (params?: ListUsersParams) => ['iam', 'users', params ?? {}] as const,
  practitionersAll: ['iam', 'practitioners'] as const,
  practitionersList: (params?: ListPractitionersParams) =>
    ['iam', 'practitioners', params ?? {}] as const,
  practitionerSpecialties: (practitionerId: string) =>
    ['iam', 'practitioners', practitionerId, 'specialties'] as const,
  specialtiesAll: ['catalog', 'specialties'] as const,
  specialtiesList: (params?: ListSpecialtiesParams) =>
    ['catalog', 'specialties', params ?? {}] as const,
}

export function useUsersQuery(params?: ListUsersParams, enabled = true) {
  return useQuery({
    queryKey: iamKeys.usersList(params),
    queryFn: () => listUsersApi(params),
    enabled,
  })
}

export function useCreateUserMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (payload: CreateUserRequest) => createUserApi(payload),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: iamKeys.usersAll })
    },
  })
}

export function useUpdateUserStatusMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ id, payload }: { id: string; payload: UpdateUserStatusRequest }) =>
      updateUserStatusApi(id, payload),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: iamKeys.usersAll })
    },
  })
}

export function usePractitionersQuery(params?: ListPractitionersParams, enabled = true) {
  return useQuery({
    queryKey: iamKeys.practitionersList(params),
    queryFn: () => listPractitionersApi(params),
    enabled,
  })
}

export function useCreatePractitionerMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (payload: UpsertPractitionerRequest) => createPractitionerApi(payload),
    onSuccess: async () => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: iamKeys.practitionersAll }),
        qc.invalidateQueries({ queryKey: iamKeys.usersAll }),
      ])
    },
  })
}

export function useUpdatePractitionerMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ id, payload }: { id: string; payload: UpsertPractitionerRequest }) =>
      updatePractitionerApi(id, payload),
    onSuccess: async () => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: iamKeys.practitionersAll }),
        qc.invalidateQueries({ queryKey: iamKeys.usersAll }),
      ])
    },
  })
}

export function usePractitionerSpecialtiesQuery(practitionerId: string | null) {
  return useQuery({
    queryKey: iamKeys.practitionerSpecialties(practitionerId ?? ''),
    queryFn: () => listPractitionerSpecialtiesApi(practitionerId ?? ''),
    enabled: Boolean(practitionerId),
  })
}

export function useAssignPractitionerSpecialtyMutation(practitionerId: string) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (payload: AssignPractitionerSpecialtyRequest) =>
      assignPractitionerSpecialtyApi(practitionerId, payload),
    onSuccess: async () => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: iamKeys.practitionerSpecialties(practitionerId) }),
        qc.invalidateQueries({ queryKey: iamKeys.practitionersAll }),
      ])
    },
  })
}

export function useRemovePractitionerSpecialtyMutation(practitionerId: string) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (assignmentId: string) =>
      removePractitionerSpecialtyApi(practitionerId, assignmentId),
    onSuccess: async () => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: iamKeys.practitionerSpecialties(practitionerId) }),
        qc.invalidateQueries({ queryKey: iamKeys.practitionersAll }),
      ])
    },
  })
}

export function useSpecialtiesQuery(params?: ListSpecialtiesParams, enabled = true) {
  return useQuery({
    queryKey: iamKeys.specialtiesList(params),
    queryFn: () => listSpecialtiesApi(params),
    enabled,
  })
}

export function useCreateSpecialtyMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (payload: UpsertSpecialtyRequest) => createSpecialtyApi(payload),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: iamKeys.specialtiesAll })
    },
  })
}

export function useUpdateSpecialtyMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ id, payload }: { id: string; payload: UpsertSpecialtyRequest }) =>
      updateSpecialtyApi(id, payload),
    onSuccess: async () => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: iamKeys.specialtiesAll }),
        qc.invalidateQueries({ queryKey: ['catalog', 'templates'] }),
        qc.invalidateQueries({ queryKey: ['catalog', 'service-packages'] }),
      ])
    },
  })
}

export function useUpdateSpecialtyPriceMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ id, payload }: { id: string; payload: UpdateSpecialtyPriceRequest }) =>
      updateSpecialtyPriceApi(id, payload),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: iamKeys.specialtiesAll })
    },
  })
}

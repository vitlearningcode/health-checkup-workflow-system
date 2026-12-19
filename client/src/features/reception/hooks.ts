import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  cancelExamCaseApi,
  createPatientApi,
  getExamCaseByIdApi,
  getPatientByIdApi,
  listExamCasesApi,
  listPatientsApi,
  registerIndividualExamCaseApi,
  updatePatientApi,
} from './api'
import type {
  CancelExamCaseRequest,
  ListExamCasesParams,
  ListPatientsParams,
  RegisterIndividualExamCaseRequest,
  UpsertPatientRequest,
} from './types'

export const receptionKeys = {
  patientsAll: ['reception', 'patients'] as const,
  patientsList: (params?: ListPatientsParams) =>
    ['reception', 'patients', 'list', params ?? {}] as const,
  patientDetail: (id: string) => ['reception', 'patients', 'detail', id] as const,
  examCasesAll: ['reception', 'exam-cases'] as const,
  examCasesList: (params?: ListExamCasesParams) =>
    ['reception', 'exam-cases', 'list', params ?? {}] as const,
  examCaseDetail: (id: string) => ['reception', 'exam-cases', 'detail', id] as const,
}

export function usePatientsQuery(params?: ListPatientsParams, enabled = true) {
  return useQuery({
    queryKey: receptionKeys.patientsList(params),
    queryFn: () => listPatientsApi(params),
    enabled,
  })
}

export function usePatientDetailQuery(id: string | undefined) {
  return useQuery({
    queryKey: receptionKeys.patientDetail(id ?? ''),
    queryFn: () => getPatientByIdApi(id ?? ''),
    enabled: Boolean(id),
  })
}

export function useCreatePatientMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (payload: UpsertPatientRequest) => createPatientApi(payload),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: receptionKeys.patientsAll })
    },
  })
}

export function useUpdatePatientMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ id, payload }: { id: string; payload: UpsertPatientRequest }) =>
      updatePatientApi(id, payload),
    onSuccess: async (updated) => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: receptionKeys.patientsAll }),
        qc.invalidateQueries({ queryKey: receptionKeys.patientDetail(updated.id) }),
        qc.invalidateQueries({ queryKey: receptionKeys.examCasesAll }),
      ])
    },
  })
}

export function useExamCasesQuery(params?: ListExamCasesParams, enabled = true) {
  return useQuery({
    queryKey: receptionKeys.examCasesList(params),
    queryFn: () => listExamCasesApi(params),
    enabled,
  })
}

export function useExamCaseDetailQuery(id: string | undefined) {
  return useQuery({
    queryKey: receptionKeys.examCaseDetail(id ?? ''),
    queryFn: () => getExamCaseByIdApi(id ?? ''),
    enabled: Boolean(id),
  })
}

export function useRegisterIndividualExamCaseMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (payload: RegisterIndividualExamCaseRequest) =>
      registerIndividualExamCaseApi(payload),
    onSuccess: async () => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: receptionKeys.examCasesAll }),
        qc.invalidateQueries({ queryKey: ['billing'] }),
      ])
    },
  })
}

export function useCancelExamCaseMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ id, payload }: { id: string; payload: CancelExamCaseRequest }) =>
      cancelExamCaseApi(id, payload),
    onSuccess: async (updated) => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: receptionKeys.examCasesAll }),
        qc.invalidateQueries({ queryKey: receptionKeys.examCaseDetail(updated.id) }),
        qc.invalidateQueries({ queryKey: ['billing'] }),
        qc.invalidateQueries({ queryKey: ['corporate'] }),
      ])
    },
  })
}

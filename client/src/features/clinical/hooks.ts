import { useMutation, useQueries, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  addSupplementalDiagnosticOrderApi,
  addSupplementalStationApi,
  batchExamineInternalMedicineApi,
  examineClinicalStationApi,
  exemptClinicalStationApi,
  getClinicalStationDetailApi,
  getClinicalStationsQueueApi,
  reopenClinicalStationApi,
} from './api'
import type {
  AddSupplementalDiagnosticOrderPayload,
  AddSupplementalStationRequest,
  BatchExamineInternalMedicineRequest,
  ExamineStationRequest,
  ExemptStationRequest,
  GetClinicalStationsQueueParams,
  ReopenStationRequest,
} from './types'

export const clinicalKeys = {
  all: ['clinical-stations'] as const,
  queue: (params?: GetClinicalStationsQueueParams) =>
    ['clinical-stations', 'queue', params ?? {}] as const,
  detail: (caseId: string, stationId: string) =>
    ['clinical-stations', 'detail', caseId, stationId] as const,
}

export function useClinicalStationsQueueQuery(params?: GetClinicalStationsQueueParams) {
  return useQuery({
    queryKey: clinicalKeys.queue(params),
    queryFn: () => getClinicalStationsQueueApi(params),
  })
}

export function useClinicalStationDetailQuery(
  caseId: string | undefined,
  stationId: string | undefined,
) {
  return useQuery({
    queryKey: clinicalKeys.detail(caseId ?? '', stationId ?? ''),
    queryFn: () => getClinicalStationDetailApi(caseId ?? '', stationId ?? ''),
    enabled: Boolean(caseId) && Boolean(stationId),
  })
}

export function useInternalMedicineStationsQueries(
  caseId: string | undefined,
  stationIds: readonly string[],
) {
  return useQueries({
    queries: stationIds.map((stationId) => ({
      queryKey: clinicalKeys.detail(caseId ?? '', stationId),
      queryFn: () => getClinicalStationDetailApi(caseId ?? '', stationId),
      enabled: Boolean(caseId) && Boolean(stationId),
    })),
  })
}

export function useExamineStationMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({
      caseId,
      stationId,
      payload,
    }: {
      caseId: string
      stationId: string
      payload: ExamineStationRequest
    }) => examineClinicalStationApi(caseId, stationId, payload),
    onSuccess: async (_data, vars) => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: clinicalKeys.all }),
        qc.invalidateQueries({ queryKey: clinicalKeys.detail(vars.caseId, vars.stationId) }),
        qc.invalidateQueries({ queryKey: ['reception', 'exam-cases'] }),
      ])
    },
  })
}

export function useBatchExamineInternalMedicineMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({
      caseId,
      payload,
    }: {
      caseId: string
      payload: BatchExamineInternalMedicineRequest
    }) => batchExamineInternalMedicineApi(caseId, payload),
    onSuccess: async () => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: clinicalKeys.all }),
        qc.invalidateQueries({ queryKey: ['reception', 'exam-cases'] }),
      ])
    },
  })
}

export function useExemptStationMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({
      caseId,
      stationId,
      payload,
    }: {
      caseId: string
      stationId: string
      payload: ExemptStationRequest
    }) => exemptClinicalStationApi(caseId, stationId, payload),
    onSuccess: async (_data, vars) => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: clinicalKeys.all }),
        qc.invalidateQueries({ queryKey: clinicalKeys.detail(vars.caseId, vars.stationId) }),
        qc.invalidateQueries({ queryKey: ['reception', 'exam-cases'] }),
      ])
    },
  })
}

export function useReopenStationMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({
      caseId,
      stationId,
      payload,
    }: {
      caseId: string
      stationId: string
      payload: ReopenStationRequest
    }) => reopenClinicalStationApi(caseId, stationId, payload),
    onSuccess: async (_data, vars) => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: clinicalKeys.all }),
        qc.invalidateQueries({ queryKey: clinicalKeys.detail(vars.caseId, vars.stationId) }),
        qc.invalidateQueries({ queryKey: ['reception', 'exam-cases'] }),
      ])
    },
  })
}

export function useAddSupplementalStationMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({
      caseId,
      payload,
    }: {
      caseId: string
      payload: AddSupplementalStationRequest
    }) => addSupplementalStationApi(caseId, payload),
    onSuccess: async () => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: clinicalKeys.all }),
        qc.invalidateQueries({ queryKey: ['reception', 'exam-cases'] }),
      ])
    },
  })
}

export function useAddSupplementalDiagnosticFromClinicalMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (payload: AddSupplementalDiagnosticOrderPayload) =>
      addSupplementalDiagnosticOrderApi(payload),
    onSuccess: async () => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: clinicalKeys.all }),
        qc.invalidateQueries({ queryKey: ['diagnostic-orders'] }),
        qc.invalidateQueries({ queryKey: ['reception', 'exam-cases'] }),
      ])
    },
  })
}

import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  createDiagnosticServiceApi,
  listDiagnosticServicesApi,
  updateDiagnosticServiceApi,
  updateDiagnosticServicePriceApi,
} from './api'
import type {
  ListDiagnosticServicesParams,
  UpdateDiagnosticServicePriceRequest,
  UpsertDiagnosticServiceRequest,
} from './types'

export const diagnosticKeys = {
  all: ['diagnostics', 'services'] as const,
  list: (params?: ListDiagnosticServicesParams) =>
    ['diagnostics', 'services', params ?? {}] as const,
}

export function useDiagnosticServicesQuery(params?: ListDiagnosticServicesParams) {
  return useQuery({
    queryKey: diagnosticKeys.list(params),
    queryFn: () => listDiagnosticServicesApi(params),
  })
}

export function useCreateDiagnosticServiceMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (payload: UpsertDiagnosticServiceRequest) =>
      createDiagnosticServiceApi(payload),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: diagnosticKeys.all })
    },
  })
}

export function useUpdateDiagnosticServiceMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({
      id,
      payload,
    }: {
      id: string
      payload: UpsertDiagnosticServiceRequest
    }) => updateDiagnosticServiceApi(id, payload),
    onSuccess: async () => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: diagnosticKeys.all }),
        qc.invalidateQueries({ queryKey: ['catalog', 'service-packages'] }),
      ])
    },
  })
}

export function useUpdateDiagnosticServicePriceMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({
      id,
      payload,
    }: {
      id: string
      payload: UpdateDiagnosticServicePriceRequest
    }) => updateDiagnosticServicePriceApi(id, payload),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: diagnosticKeys.all })
    },
  })
}

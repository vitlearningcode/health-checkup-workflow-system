import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  cancelDiagnosticOrderApi,
  enterDiagnosticOrderResultApi,
  getDiagnosticOrderByIdApi,
  getDiagnosticOrdersQueueApi,
} from './api'
import type {
  CancelDiagnosticOrderRequest,
  EnterDiagnosticOrderResultRequest,
  GetDiagnosticOrdersQueueParams,
} from './types'

export const diagnosticWorklistKeys = {
  all: ['diagnostic-orders'] as const,
  queue: (params?: GetDiagnosticOrdersQueueParams) =>
    ['diagnostic-orders', 'queue', params ?? {}] as const,
  detail: (orderId: string) => ['diagnostic-orders', 'detail', orderId] as const,
}

export function useDiagnosticOrdersQueueQuery(params?: GetDiagnosticOrdersQueueParams) {
  return useQuery({
    queryKey: diagnosticWorklistKeys.queue(params),
    queryFn: () => getDiagnosticOrdersQueueApi(params),
  })
}

export function useDiagnosticOrderDetailQuery(orderId: string | null) {
  return useQuery({
    queryKey: diagnosticWorklistKeys.detail(orderId ?? ''),
    queryFn: () => getDiagnosticOrderByIdApi(orderId ?? ''),
    enabled: Boolean(orderId),
  })
}

export function useEnterDiagnosticOrderResultMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({
      orderId,
      payload,
    }: {
      orderId: string
      payload: EnterDiagnosticOrderResultRequest
    }) => enterDiagnosticOrderResultApi(orderId, payload),
    onSuccess: async (_data, vars) => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: diagnosticWorklistKeys.all }),
        qc.invalidateQueries({ queryKey: diagnosticWorklistKeys.detail(vars.orderId) }),
        qc.invalidateQueries({ queryKey: ['reception', 'exam-cases'] }),
      ])
    },
  })
}

export function useCancelDiagnosticOrderMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({
      orderId,
      payload,
    }: {
      orderId: string
      payload: CancelDiagnosticOrderRequest
    }) => cancelDiagnosticOrderApi(orderId, payload),
    onSuccess: async (_data, vars) => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: diagnosticWorklistKeys.all }),
        qc.invalidateQueries({ queryKey: diagnosticWorklistKeys.detail(vars.orderId) }),
        qc.invalidateQueries({ queryKey: ['reception', 'exam-cases'] }),
      ])
    },
  })
}

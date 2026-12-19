import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { receptionKeys } from '../reception/hooks'
import {
  confirmIntakePaymentApi,
  getBillingPaymentByIdApi,
  listBillingPaymentsApi,
  listPendingBillingCasesApi,
} from './api'
import type {
  ConfirmPaymentRequest,
  ListBillingPaymentsParams,
  ListPendingBillingCasesParams,
} from './types'

export const billingKeys = {
  all: ['billing'] as const,
  pendingCases: (params?: ListPendingBillingCasesParams) =>
    ['billing', 'pending-cases', params ?? {}] as const,
  paymentsList: (params?: ListBillingPaymentsParams) =>
    ['billing', 'payments', 'list', params ?? {}] as const,
  paymentDetail: (id: string) => ['billing', 'payments', 'detail', id] as const,
}

export function usePendingBillingCasesQuery(params?: ListPendingBillingCasesParams) {
  return useQuery({
    queryKey: billingKeys.pendingCases(params),
    queryFn: () => listPendingBillingCasesApi(params),
  })
}

export function useBillingPaymentsQuery(params?: ListBillingPaymentsParams) {
  return useQuery({
    queryKey: billingKeys.paymentsList(params),
    queryFn: () => listBillingPaymentsApi(params),
  })
}

export function useBillingPaymentDetailQuery(id: string | undefined) {
  return useQuery({
    queryKey: billingKeys.paymentDetail(id ?? ''),
    queryFn: () => getBillingPaymentByIdApi(id ?? ''),
    enabled: Boolean(id),
  })
}

export function useConfirmIntakePaymentMutation() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (payload: ConfirmPaymentRequest) => confirmIntakePaymentApi(payload),
    onSuccess: async () => {
      await Promise.all([
        qc.invalidateQueries({ queryKey: billingKeys.all }),
        qc.invalidateQueries({ queryKey: receptionKeys.examCasesAll }),
      ])
    },
  })
}

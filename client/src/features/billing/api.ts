import { apiClient } from '../../shared/api/apiClient'
import type {
  BillingPaymentDto,
  ConfirmPaymentRequest,
  ListBillingPaymentsParams,
  ListPendingBillingCasesParams,
  PendingBillingCaseDto,
} from './types'

export async function listPendingBillingCasesApi(
  params?: ListPendingBillingCasesParams,
): Promise<PendingBillingCaseDto[]> {
  const { data } = await apiClient.get<PendingBillingCaseDto[]>('/api/v1/billing/pending-cases', {
    params: {
      search: params?.search || undefined,
    },
  })
  return data
}

export async function confirmIntakePaymentApi(
  payload: ConfirmPaymentRequest,
): Promise<BillingPaymentDto> {
  const { data } = await apiClient.post<BillingPaymentDto>('/api/v1/billing/payments', payload)
  return data
}

export async function listBillingPaymentsApi(
  params?: ListBillingPaymentsParams,
): Promise<BillingPaymentDto[]> {
  const { data } = await apiClient.get<BillingPaymentDto[]>('/api/v1/billing/payments', {
    params: {
      examCaseId: params?.examCaseId || undefined,
      paymentMethod: params?.paymentMethod || undefined,
      search: params?.search || undefined,
    },
  })
  return data
}

export async function getBillingPaymentByIdApi(id: string): Promise<BillingPaymentDto> {
  const { data } = await apiClient.get<BillingPaymentDto>(`/api/v1/billing/payments/${id}`)
  return data
}

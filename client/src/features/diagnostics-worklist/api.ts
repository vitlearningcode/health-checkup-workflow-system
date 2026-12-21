import { apiClient } from '../../shared/api/apiClient'
import type {
  CancelDiagnosticOrderRequest,
  DiagnosticOrderDetailDto,
  DiagnosticOrderQueueItemDto,
  EnterDiagnosticOrderResultRequest,
  GetDiagnosticOrdersQueueParams,
} from './types'

export async function getDiagnosticOrdersQueueApi(
  params?: GetDiagnosticOrdersQueueParams,
): Promise<DiagnosticOrderQueueItemDto[]> {
  const query: Record<string, string> = {}
  if (params?.category) {
    query.category = params.category
  }
  if (params?.status) {
    query.status = params.status
  }
  if (params?.examCaseId) {
    query.examCaseId = params.examCaseId
  }
  if (params?.search && params.search.trim().length > 0) {
    query.search = params.search.trim()
  }

  const res = await apiClient.get<DiagnosticOrderQueueItemDto[]>(
    '/api/v1/diagnostic-orders/queue',
    { params: query },
  )
  return res.data
}

export async function getDiagnosticOrderByIdApi(
  orderId: string,
): Promise<DiagnosticOrderDetailDto> {
  const res = await apiClient.get<DiagnosticOrderDetailDto>(
    `/api/v1/diagnostic-orders/${orderId}`,
  )
  return res.data
}

export async function enterDiagnosticOrderResultApi(
  orderId: string,
  payload: EnterDiagnosticOrderResultRequest,
): Promise<DiagnosticOrderDetailDto> {
  const res = await apiClient.put<DiagnosticOrderDetailDto>(
    `/api/v1/diagnostic-orders/${orderId}/result`,
    payload,
  )
  return res.data
}

export async function cancelDiagnosticOrderApi(
  orderId: string,
  payload: CancelDiagnosticOrderRequest,
): Promise<DiagnosticOrderDetailDto> {
  const res = await apiClient.post<DiagnosticOrderDetailDto>(
    `/api/v1/diagnostic-orders/${orderId}/cancel`,
    payload,
  )
  return res.data
}

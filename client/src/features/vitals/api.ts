import { apiClient } from '../../shared/api/apiClient'
import type {
  GetVitalsQueueParams,
  UpsertVitalSignsRequest,
  VitalSignsDto,
  VitalSignsQueueItemDto,
} from './types'

export async function getVitalsQueueApi(
  params?: GetVitalsQueueParams,
): Promise<VitalSignsQueueItemDto[]> {
  const query: Record<string, string | boolean> = {}
  if (params?.measuredOnly === true) {
    query.measuredOnly = true
  } else if (params?.pendingOnly === true) {
    query.pendingOnly = true
  }
  if (params?.search && params.search.trim().length > 0) {
    query.search = params.search.trim()
  }

  const res = await apiClient.get<VitalSignsQueueItemDto[]>('/api/v1/vitals/queue', {
    params: query,
  })
  return res.data
}

export async function getCaseVitalSignsApi(caseId: string): Promise<VitalSignsDto> {
  const res = await apiClient.get<VitalSignsDto>(`/api/v1/exam-cases/${caseId}/vitals`)
  return res.data
}

export async function upsertVitalSignsApi(
  caseId: string,
  payload: UpsertVitalSignsRequest,
): Promise<VitalSignsDto> {
  const res = await apiClient.put<VitalSignsDto>(
    `/api/v1/exam-cases/${caseId}/vitals`,
    payload,
  )
  return res.data
}

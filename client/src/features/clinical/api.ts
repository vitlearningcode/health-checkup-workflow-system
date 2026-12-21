import { apiClient } from '../../shared/api/apiClient'
import type { StationExecutionDto } from '../reception/types'
import type {
  AddSupplementalDiagnosticOrderPayload,
  AddSupplementalStationRequest,
  BatchExamineInternalMedicineRequest,
  ClinicalStationDetailDto,
  ClinicalStationQueueItemDto,
  ExamineStationRequest,
  ExemptStationRequest,
  GetClinicalStationsQueueParams,
  ReopenStationRequest,
} from './types'

export async function getClinicalStationsQueueApi(
  params?: GetClinicalStationsQueueParams,
): Promise<ClinicalStationQueueItemDto[]> {
  const query: Record<string, string> = {}
  if (params?.specialtyId) {
    query.specialtyId = params.specialtyId
  }
  if (params?.stationStatus) {
    query.stationStatus = params.stationStatus
  }
  if (params?.search && params.search.trim().length > 0) {
    query.search = params.search.trim()
  }

  const res = await apiClient.get<ClinicalStationQueueItemDto[]>(
    '/api/v1/clinical-stations/queue',
    { params: query },
  )
  return res.data
}

export async function getClinicalStationDetailApi(
  caseId: string,
  stationId: string,
): Promise<ClinicalStationDetailDto> {
  const res = await apiClient.get<ClinicalStationDetailDto>(
    `/api/v1/exam-cases/${caseId}/stations/${stationId}`,
  )
  return res.data
}

export async function examineClinicalStationApi(
  caseId: string,
  stationId: string,
  payload: ExamineStationRequest,
): Promise<ClinicalStationDetailDto> {
  const res = await apiClient.put<ClinicalStationDetailDto>(
    `/api/v1/exam-cases/${caseId}/stations/${stationId}/examine`,
    payload,
  )
  return res.data
}

export async function batchExamineInternalMedicineApi(
  caseId: string,
  payload: BatchExamineInternalMedicineRequest,
): Promise<ClinicalStationDetailDto[]> {
  const res = await apiClient.post<ClinicalStationDetailDto[]>(
    `/api/v1/exam-cases/${caseId}/stations/internal-medicine/batch-examine`,
    payload,
  )
  return res.data
}

export async function exemptClinicalStationApi(
  caseId: string,
  stationId: string,
  payload: ExemptStationRequest,
): Promise<ClinicalStationDetailDto> {
  const res = await apiClient.post<ClinicalStationDetailDto>(
    `/api/v1/exam-cases/${caseId}/stations/${stationId}/exempt`,
    payload,
  )
  return res.data
}

export async function reopenClinicalStationApi(
  caseId: string,
  stationId: string,
  payload: ReopenStationRequest,
): Promise<ClinicalStationDetailDto> {
  const res = await apiClient.post<ClinicalStationDetailDto>(
    `/api/v1/exam-cases/${caseId}/stations/${stationId}/reopen`,
    payload,
  )
  return res.data
}

export async function addSupplementalStationApi(
  caseId: string,
  payload: AddSupplementalStationRequest,
): Promise<StationExecutionDto> {
  const res = await apiClient.post<StationExecutionDto>(
    `/api/v1/exam-cases/${caseId}/stations/supplemental`,
    payload,
  )
  return res.data
}

export async function addSupplementalDiagnosticOrderApi(
  payload: AddSupplementalDiagnosticOrderPayload,
): Promise<{ orderId: string; serviceNameSnapshot: string; priceSnapshot: number }> {
  const res = await apiClient.post<{
    orderId: string
    serviceNameSnapshot: string
    priceSnapshot: number
  }>('/api/v1/diagnostic-orders/supplemental', payload)
  return res.data
}

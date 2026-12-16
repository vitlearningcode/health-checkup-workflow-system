import { apiClient } from '../../shared/api/apiClient'
import type {
  DiagnosticServiceDto,
  ListDiagnosticServicesParams,
  UpdateDiagnosticServicePriceRequest,
  UpsertDiagnosticServiceRequest,
} from './types'

export async function listDiagnosticServicesApi(
  params?: ListDiagnosticServicesParams,
): Promise<DiagnosticServiceDto[]> {
  const response = await apiClient.get<DiagnosticServiceDto[]>(
    '/api/v1/diagnostic-services',
    { params },
  )
  return response.data
}

export async function createDiagnosticServiceApi(
  payload: UpsertDiagnosticServiceRequest,
): Promise<DiagnosticServiceDto> {
  const response = await apiClient.post<DiagnosticServiceDto>(
    '/api/v1/diagnostic-services',
    payload,
  )
  return response.data
}

export async function updateDiagnosticServiceApi(
  id: string,
  payload: UpsertDiagnosticServiceRequest,
): Promise<DiagnosticServiceDto> {
  const response = await apiClient.put<DiagnosticServiceDto>(
    `/api/v1/diagnostic-services/${id}`,
    payload,
  )
  return response.data
}

export async function updateDiagnosticServicePriceApi(
  id: string,
  payload: UpdateDiagnosticServicePriceRequest,
): Promise<DiagnosticServiceDto> {
  const response = await apiClient.patch<DiagnosticServiceDto>(
    `/api/v1/diagnostic-services/${id}/price`,
    payload,
  )
  return response.data
}

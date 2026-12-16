import { apiClient } from '../../shared/api/apiClient'
import type {
  AddServicePackageItemRequest,
  ClinicalParameterDefDto,
  ClinicalParameterRequest,
  CreateTemplateRequest,
  ExamTemplateDetailDto,
  ExamTemplateSummaryDto,
  GetTemplateByIdParams,
  ListServicePackagesParams,
  ListTemplatesParams,
  ServicePackageDto,
  ServicePackageItemDto,
  UpsertServicePackageRequest,
} from './types'

export async function listTemplatesApi(
  params?: ListTemplatesParams,
): Promise<ExamTemplateSummaryDto[]> {
  const response = await apiClient.get<ExamTemplateSummaryDto[]>('/api/v1/templates', {
    params,
  })
  return response.data
}

export async function getTemplateByIdApi(
  id: string,
  params?: GetTemplateByIdParams,
): Promise<ExamTemplateDetailDto> {
  const response = await apiClient.get<ExamTemplateDetailDto>(`/api/v1/templates/${id}`, {
    params,
  })
  return response.data
}

export async function createTemplateApi(
  payload: CreateTemplateRequest,
): Promise<ExamTemplateDetailDto> {
  const response = await apiClient.post<ExamTemplateDetailDto>('/api/v1/templates', payload)
  return response.data
}

export async function cloneTemplateApi(id: string): Promise<ExamTemplateDetailDto> {
  const response = await apiClient.post<ExamTemplateDetailDto>(
    `/api/v1/templates/${id}/clone`,
  )
  return response.data
}

export async function activateTemplateApi(id: string): Promise<ExamTemplateDetailDto> {
  const response = await apiClient.post<ExamTemplateDetailDto>(
    `/api/v1/templates/${id}/activate`,
  )
  return response.data
}

export async function addClinicalParameterApi(
  templateId: string,
  payload: ClinicalParameterRequest,
): Promise<ClinicalParameterDefDto> {
  const response = await apiClient.post<ClinicalParameterDefDto>(
    `/api/v1/templates/${templateId}/parameters`,
    payload,
  )
  return response.data
}

export async function updateClinicalParameterApi(
  templateId: string,
  paramId: string,
  payload: ClinicalParameterRequest,
): Promise<ClinicalParameterDefDto> {
  const response = await apiClient.put<ClinicalParameterDefDto>(
    `/api/v1/templates/${templateId}/parameters/${paramId}`,
    payload,
  )
  return response.data
}

export async function deleteClinicalParameterApi(
  templateId: string,
  paramId: string,
): Promise<void> {
  await apiClient.delete(`/api/v1/templates/${templateId}/parameters/${paramId}`)
}

export async function listServicePackagesApi(
  params?: ListServicePackagesParams,
): Promise<ServicePackageDto[]> {
  const response = await apiClient.get<ServicePackageDto[]>('/api/v1/service-packages', {
    params,
  })
  return response.data
}

export async function getServicePackageByIdApi(id: string): Promise<ServicePackageDto> {
  const response = await apiClient.get<ServicePackageDto>(`/api/v1/service-packages/${id}`)
  return response.data
}

export async function createServicePackageApi(
  payload: UpsertServicePackageRequest,
): Promise<ServicePackageDto> {
  const response = await apiClient.post<ServicePackageDto>(
    '/api/v1/service-packages',
    payload,
  )
  return response.data
}

export async function updateServicePackageApi(
  id: string,
  payload: UpsertServicePackageRequest,
): Promise<ServicePackageDto> {
  const response = await apiClient.put<ServicePackageDto>(
    `/api/v1/service-packages/${id}`,
    payload,
  )
  return response.data
}

export async function addServicePackageItemApi(
  packageId: string,
  payload: AddServicePackageItemRequest,
): Promise<ServicePackageItemDto> {
  const response = await apiClient.post<ServicePackageItemDto>(
    `/api/v1/service-packages/${packageId}/items`,
    payload,
  )
  return response.data
}

export async function removeServicePackageItemApi(
  packageId: string,
  itemId: string,
): Promise<void> {
  await apiClient.delete(`/api/v1/service-packages/${packageId}/items/${itemId}`)
}

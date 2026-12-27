import { apiClient } from '../../shared/api/apiClient'
import { downloadBlob } from '../../shared/api/downloadBlob'
import type { ExamCaseDetailDto } from '../reception/types'
import type {
  BatchImportJobDto,
  CheckInCorporateCaseRequest,
  CorporateCheckInQueueItemDto,
  CorporateContractDto,
  GetCorporateCheckInQueueParams,
  ListCorporateContractsParams,
  UpsertCorporateContractRequest,
} from './types'

export async function listCorporateContractsApi(
  params?: ListCorporateContractsParams,
): Promise<CorporateContractDto[]> {
  const { data } = await apiClient.get<CorporateContractDto[]>('/api/v1/corporate-contracts', {
    params: {
      status: params?.status || undefined,
      search: params?.search || undefined,
    },
  })
  return data
}

export async function getCorporateContractByIdApi(id: string): Promise<CorporateContractDto> {
  const { data } = await apiClient.get<CorporateContractDto>(`/api/v1/corporate-contracts/${id}`)
  return data
}

export async function createCorporateContractApi(
  payload: UpsertCorporateContractRequest,
): Promise<CorporateContractDto> {
  const { data } = await apiClient.post<CorporateContractDto>(
    '/api/v1/corporate-contracts',
    payload,
  )
  return data
}

export async function updateCorporateContractApi(
  id: string,
  payload: UpsertCorporateContractRequest,
): Promise<CorporateContractDto> {
  const { data } = await apiClient.put<CorporateContractDto>(
    `/api/v1/corporate-contracts/${id}`,
    payload,
  )
  return data
}

export async function downloadCorporateImportTemplateApi(): Promise<void> {
  await downloadBlob(
    '/api/v1/corporate-contracts/import-template',
    'Mau_Import_NhanSu_KhamDoan.xlsx',
  )
}

export async function validateCorporateBatchImportApi(
  contractId: string,
  file: File,
): Promise<BatchImportJobDto> {
  const formData = new FormData()
  formData.append('file', file)
  const { data } = await apiClient.post<BatchImportJobDto>(
    `/api/v1/corporate-contracts/${contractId}/batch-imports/validate`,
    formData,
    {
      headers: {
        'Content-Type': 'multipart/form-data',
      },
    },
  )
  return data
}

export async function getBatchImportJobApi(batchId: string): Promise<BatchImportJobDto> {
  const { data } = await apiClient.get<BatchImportJobDto>(
    `/api/v1/corporate-contracts/batch-imports/${batchId}`,
  )
  return data
}

export async function cancelCorporateBatchImportApi(
  batchId: string,
  reason?: string,
): Promise<BatchImportJobDto> {
  const { data } = await apiClient.post<BatchImportJobDto>(
    `/api/v1/corporate-contracts/batch-imports/${batchId}/cancel`,
    { reason: reason?.trim() || null },
  )
  return data
}

export async function downloadCorporateBatchErrorReportApi(
  batchId: string,
  contractCode: string,
): Promise<void> {
  await downloadBlob(
    `/api/v1/corporate-contracts/batch-imports/${batchId}/error-report`,
    `BaoCao_DongLoi_${contractCode}.xlsx`,
  )
}

export async function commitCorporateBatchImportApi(batchId: string): Promise<BatchImportJobDto> {
  const { data } = await apiClient.post<BatchImportJobDto>(
    `/api/v1/corporate-contracts/batch-imports/${batchId}/commit`,
  )
  return data
}

export async function getCorporateCheckInQueueApi(
  contractId: string,
  params?: GetCorporateCheckInQueueParams,
): Promise<CorporateCheckInQueueItemDto[]> {
  const { data } = await apiClient.get<CorporateCheckInQueueItemDto[]>(
    `/api/v1/corporate-contracts/${contractId}/check-in-queue`,
    {
      params: {
        search: params?.search || undefined,
        checkedIn: params?.checkedIn !== undefined ? params.checkedIn : undefined,
      },
    },
  )
  return data
}

export async function checkInCorporateCaseApi(
  examCaseId: string,
  payload: CheckInCorporateCaseRequest,
): Promise<ExamCaseDetailDto> {
  const { data } = await apiClient.post<ExamCaseDetailDto>(
    `/api/v1/exam-cases/${examCaseId}/check-in`,
    payload,
  )
  return data
}

export async function downloadCorporateSummaryReportApi(
  contractId: string,
  contractCode?: string,
): Promise<void> {
  const safeCode = (contractCode ?? contractId).replace(/[/\\]/g, '-')
  await downloadBlob(
    `/api/v1/corporate-contracts/${contractId}/summary-report`,
    `BaoCao_TongHop_KSK_${safeCode}.xlsx`,
  )
}

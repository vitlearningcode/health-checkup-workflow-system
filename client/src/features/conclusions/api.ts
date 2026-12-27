import { apiClient } from '../../shared/api/apiClient'
import { downloadBlob, openBlobInNewTab } from '../../shared/api/downloadBlob'
import type {
  ConcludeExamCaseRequest,
  ConclusionQueueItemDto,
  ConclusionVersionDto,
  ExamCaseAuditLogDto,
  ExamCaseConclusionReviewDto,
  ExamCaseReadinessEvaluationDto,
  GetConclusionsQueueParams,
  OpenExamCaseAmendmentRequest,
  OpenExamCaseAmendmentResultDto,
  PatientExamHistoryItemDto,
} from './types'

export async function getConclusionsQueueApi(
  params?: GetConclusionsQueueParams,
): Promise<ConclusionQueueItemDto[]> {
  const { data } = await apiClient.get<ConclusionQueueItemDto[]>('/api/v1/conclusions/queue', {
    params: {
      status: params?.status || undefined,
      purposeType: params?.purposeType || undefined,
      corporateContractId: params?.corporateContractId || undefined,
      search: params?.search || undefined,
    },
  })
  return data
}

export async function getExamCaseConclusionReviewApi(
  caseId: string,
): Promise<ExamCaseConclusionReviewDto> {
  const { data } = await apiClient.get<ExamCaseConclusionReviewDto>(
    `/api/v1/exam-cases/${caseId}/conclusion-review`,
  )
  return data
}

export async function getExamCaseReadinessApi(
  caseId: string,
): Promise<ExamCaseReadinessEvaluationDto> {
  const { data } = await apiClient.get<ExamCaseReadinessEvaluationDto>(
    `/api/v1/exam-cases/${caseId}/readiness`,
  )
  return data
}

export async function concludeExamCaseApi(
  caseId: string,
  payload: ConcludeExamCaseRequest,
): Promise<ConclusionVersionDto> {
  const { data } = await apiClient.post<ConclusionVersionDto>(
    `/api/v1/exam-cases/${caseId}/conclude`,
    payload,
  )
  return data
}

export async function openExamCaseAmendmentApi(
  caseId: string,
  payload: OpenExamCaseAmendmentRequest,
): Promise<OpenExamCaseAmendmentResultDto> {
  const { data } = await apiClient.post<OpenExamCaseAmendmentResultDto>(
    `/api/v1/exam-cases/${caseId}/amend`,
    payload,
  )
  return data
}

export async function getExamCaseAuditLogsApi(
  caseId: string,
): Promise<ExamCaseAuditLogDto[]> {
  const { data } = await apiClient.get<ExamCaseAuditLogDto[]>(
    `/api/v1/exam-cases/${caseId}/audit-logs`,
  )
  return data
}

export async function getPatientExamHistoryApi(
  patientId: string,
): Promise<PatientExamHistoryItemDto[]> {
  const { data } = await apiClient.get<PatientExamHistoryItemDto[]>(
    `/api/v1/patients/${patientId}/exam-history`,
  )
  return data
}

export interface Mau03PdfOptions {
  versionId?: string
  caseCode?: string
  versionNo?: number
  mode?: 'download' | 'preview'
}

export async function downloadMau03Pdf(
  caseId: string,
  options?: Mau03PdfOptions,
): Promise<void> {
  const url = `/api/v1/exam-cases/${caseId}/pdf`
  const params = options?.versionId ? { versionId: options.versionId } : undefined

  if (options?.mode === 'preview') {
    await openBlobInNewTab(url, params)
    return
  }

  const safeCode = (options?.caseCode ?? caseId).replace(/[/\\]/g, '-')
  const versionSuffix = options?.versionNo ? `_v${options.versionNo}` : ''
  await downloadBlob(url, `GKSK_Mau03_${safeCode}${versionSuffix}.pdf`, params)
}

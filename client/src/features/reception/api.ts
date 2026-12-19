import { apiClient } from '../../shared/api/apiClient'
import type {
  CancelExamCaseRequest,
  ExamCaseDetailDto,
  ExamCaseListItemDto,
  ListExamCasesParams,
  ListPatientsParams,
  PatientDto,
  RegisterIndividualExamCaseRequest,
  UpsertPatientRequest,
} from './types'

export async function listPatientsApi(params?: ListPatientsParams): Promise<PatientDto[]> {
  const { data } = await apiClient.get<PatientDto[]>('/api/v1/patients', {
    params: {
      search: params?.search || undefined,
      citizenId: params?.citizenId || undefined,
      fullName: params?.fullName || undefined,
      phoneNumber: params?.phoneNumber || undefined,
    },
  })
  return data
}

export async function getPatientByIdApi(id: string): Promise<PatientDto> {
  const { data } = await apiClient.get<PatientDto>(`/api/v1/patients/${id}`)
  return data
}

export async function createPatientApi(payload: UpsertPatientRequest): Promise<PatientDto> {
  const { data } = await apiClient.post<PatientDto>('/api/v1/patients', payload)
  return data
}

export async function updatePatientApi(
  id: string,
  payload: UpsertPatientRequest,
): Promise<PatientDto> {
  const { data } = await apiClient.put<PatientDto>(`/api/v1/patients/${id}`, payload)
  return data
}

export async function listExamCasesApi(
  params?: ListExamCasesParams,
): Promise<ExamCaseListItemDto[]> {
  const { data } = await apiClient.get<ExamCaseListItemDto[]>('/api/v1/exam-cases', {
    params: {
      status: params?.status || undefined,
      examMode: params?.examMode || undefined,
      purposeType: params?.purposeType || undefined,
      billingStatus: params?.billingStatus || undefined,
      corporateContractId: params?.corporateContractId || undefined,
      search: params?.search || undefined,
    },
  })
  return data
}

export async function getExamCaseByIdApi(id: string): Promise<ExamCaseDetailDto> {
  const { data } = await apiClient.get<ExamCaseDetailDto>(`/api/v1/exam-cases/${id}`)
  return data
}

export async function registerIndividualExamCaseApi(
  payload: RegisterIndividualExamCaseRequest,
): Promise<ExamCaseDetailDto> {
  const { data } = await apiClient.post<ExamCaseDetailDto>(
    '/api/v1/exam-cases/individual',
    payload,
  )
  return data
}

export async function cancelExamCaseApi(
  id: string,
  payload: CancelExamCaseRequest,
): Promise<ExamCaseDetailDto> {
  const { data } = await apiClient.post<ExamCaseDetailDto>(
    `/api/v1/exam-cases/${id}/cancel`,
    payload,
  )
  return data
}

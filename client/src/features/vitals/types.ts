import type {
  ExamCaseStatus,
  ExamPurposeType,
  PatientGender,
} from '../../shared/constants/domain'

export interface VitalSignsDto {
  id: string
  examCaseId: string
  heightCm: number | null
  weightKg: number | null
  bmi: number | null
  pulseRate: number | null
  systolicBp: number | null
  diastolicBp: number | null
  respiratoryRate: number | null
  temperatureC: number | null
  physicalClassification: number | null
  extraMetricsJson: string | null
  recordedBy: string
  recordedByCode: string | null
  recordedByName: string | null
  recordedAt: string
  updatedAt: string
  rowVersion: number
}

export interface VitalSignsQueueItemDto {
  examCaseId: string
  caseCode: string
  patientId: string
  patientFullName: string
  citizenId: string
  dateOfBirth: string
  gender: PatientGender
  purposeType: ExamPurposeType
  servicePackageName: string | null
  caseStatus: ExamCaseStatus
  requiresVitals: boolean
  isMeasured: boolean
  vitalSigns: VitalSignsDto | null
  registeredAt: string
}

export interface GetVitalsQueueParams {
  measuredOnly?: boolean
  pendingOnly?: boolean
  search?: string
}

export interface UpsertVitalSignsRequest {
  heightCm: number | null
  weightKg: number | null
  pulseRate: number | null
  systolicBp: number | null
  diastolicBp: number | null
  respiratoryRate: number | null
  temperatureC: number | null
  physicalClassification: number | null
  extraMetricsJson?: string | null
  practitionerId?: string | null
  rowVersion?: number | null
  reason?: string | null
}

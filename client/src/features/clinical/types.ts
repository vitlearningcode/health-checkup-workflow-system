import type {
  ClinicalAbnormalFlag,
  ClinicalParameterDataType,
  ExamCaseStatus,
  ExamPurposeType,
  PatientGender,
  StationOrderSource,
  StationStatus,
} from '../../shared/constants/domain'
import type { VitalSignsDto } from '../vitals/types'

export interface ClinicalStationQueueItemDto {
  stationId: string
  examCaseId: string
  caseCode: string
  caseStatus: ExamCaseStatus
  purposeType: ExamPurposeType
  patientId: string
  patientFullName: string
  citizenId: string
  dateOfBirth: string
  gender: PatientGender
  specialtyId: string
  specialtyCode: string
  specialtyName: string
  parentSpecialtyId: string | null
  orderSource: StationOrderSource
  isRequired: boolean
  allowExemption: boolean
  stationStatus: StationStatus
  specialtyClassification: number | null
  hasAbnormalFinding: boolean
  practitionerId: string | null
  practitionerName: string | null
  orderedAt: string
  completedAt: string | null
  rowVersion: number
}

export interface ClinicalParameterObservationDto {
  parameterDefId: string
  paramCode: string
  paramName: string
  subGroup: string | null
  dataType: ClinicalParameterDataType
  unit: string | null
  enumOptionsJson: string | null
  validMin: number | null
  validMax: number | null
  normalMinMale: number | null
  normalMaxMale: number | null
  normalMinFemale: number | null
  normalMaxFemale: number | null
  isRequired: boolean
  applicableGender: string
  displayOrder: number
  observationId: string | null
  valueNumeric: number | null
  valueText: string | null
  valueBool: boolean | null
  valueCode: string | null
  abnormalFlag: string | null
  note: string | null
  updatedAt: string | null
}

export interface ClinicalStationDetailDto {
  stationId: string
  examCaseId: string
  caseCode: string
  caseStatus: ExamCaseStatus
  purposeType: ExamPurposeType
  templateVersionId: string
  templateFormCode: string
  patientId: string
  patientFullName: string
  citizenId: string
  dateOfBirth: string
  gender: PatientGender
  medicalHistoryJson: string
  vitalSigns: VitalSignsDto | null
  specialtyId: string
  specialtyCode: string
  specialtyName: string
  parentSpecialtyId: string | null
  orderSource: StationOrderSource
  priceSnapshot: number
  isRequired: boolean
  allowExemption: boolean
  status: StationStatus
  exemptionReason: string | null
  specialtyConclusion: string | null
  specialtyClassification: number | null
  hasAbnormalFinding: boolean
  orderedBy: string
  orderedAt: string
  practitionerId: string | null
  practitionerCode: string | null
  practitionerName: string | null
  startedAt: string | null
  completedAt: string | null
  updatedAt: string
  rowVersion: number
  parameters: ClinicalParameterObservationDto[]
}

export interface ParameterObservationInput {
  parameterDefId: string
  valueNumeric: number | null
  valueText: string | null
  valueBool: boolean | null
  valueCode: string | null
  abnormalFlag?: string | null
  note?: string | null
}

export interface ExamineStationRequest {
  targetStatus: 'IN_PROGRESS' | 'COMPLETED'
  specialtyConclusion: string | null
  specialtyClassification: number | null
  observations: ParameterObservationInput[]
  rowVersion: number
  reason?: string | null
}

export interface InternalMedicineStationExamineItem {
  stationId: string
  targetStatus: 'IN_PROGRESS' | 'COMPLETED'
  specialtyConclusion: string | null
  specialtyClassification: number | null
  observations: ParameterObservationInput[]
  rowVersion: number
}

export interface BatchExamineInternalMedicineRequest {
  items: InternalMedicineStationExamineItem[]
  reason?: string | null
}

export interface ExemptStationRequest {
  exemptionReason: string
  rowVersion?: number | null
}

export interface ReopenStationRequest {
  reason: string
  rowVersion?: number | null
}

export interface AddSupplementalStationRequest {
  specialtyId: string
  isRequired?: boolean
  reason?: string | null
}

export interface AddSupplementalDiagnosticOrderPayload {
  examCaseId: string
  diagnosticServiceId: string
  orderedFromStationId?: string | null
  isRequired?: boolean
  reason?: string | null
}

export interface GetClinicalStationsQueueParams {
  specialtyId?: string
  stationStatus?: string
  search?: string
}

export interface ParameterDraftValue {
  numericText: string
  textValue: string
  boolValue: boolean | null
  codeValue: string
  abnormalFlag: ClinicalAbnormalFlag
  note: string
}

export interface StationDraftState {
  observations: Record<string, ParameterDraftValue>
  specialtyConclusion: string
  specialtyClassification: number | null
  reason: string
}

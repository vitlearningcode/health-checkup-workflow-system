import type {
  ClinicalAbnormalFlag,
  DiagnosticCategory,
  DiagnosticOrderStatus,
  DiagnosticResultDataType,
  ExamCaseStatus,
  PatientGender,
  StationOrderSource,
} from '../../shared/constants/domain'

export interface DiagnosticOrderQueueItemDto {
  orderId: string
  examCaseId: string
  caseCode: string
  caseStatus: ExamCaseStatus
  patientId: string
  patientFullName: string
  citizenId: string
  dateOfBirth: string
  gender: PatientGender
  orderedFromStationId: string | null
  diagnosticServiceId: string
  serviceCode: string
  category: DiagnosticCategory
  resultDataType: DiagnosticResultDataType
  serviceNameSnapshot: string
  priceSnapshot: number
  unitSnapshot: string | null
  refRangeSnapshot: string | null
  orderSource: StationOrderSource
  isRequired: boolean
  status: DiagnosticOrderStatus
  resultNumeric: number | null
  resultText: string | null
  abnormalFlag: ClinicalAbnormalFlag
  orderedAt: string
  resultedBy: string | null
  resultedByName: string | null
  resultedAt: string | null
  rowVersion: number
}

export interface DiagnosticOrderDetailDto {
  orderId: string
  examCaseId: string
  caseCode: string
  caseStatus: ExamCaseStatus
  patientId: string
  patientFullName: string
  citizenId: string
  dateOfBirth: string
  gender: PatientGender
  orderedFromStationId: string | null
  diagnosticServiceId: string
  serviceCode: string
  category: DiagnosticCategory
  resultDataType: DiagnosticResultDataType
  refMinMale: number | null
  refMaxMale: number | null
  refMinFemale: number | null
  refMaxFemale: number | null
  refTextNormal: string | null
  serviceNameSnapshot: string
  priceSnapshot: number
  unitSnapshot: string | null
  refRangeSnapshot: string | null
  orderSource: StationOrderSource
  isRequired: boolean
  status: DiagnosticOrderStatus
  resultNumeric: number | null
  resultText: string | null
  resultDetailsJson: string | null
  abnormalFlag: ClinicalAbnormalFlag
  attachmentUrl: string | null
  orderedBy: string
  orderedAt: string
  resultedBy: string | null
  resultedByCode: string | null
  resultedByName: string | null
  resultedAt: string | null
  updatedAt: string
  rowVersion: number
}

export interface GetDiagnosticOrdersQueueParams {
  category?: string
  status?: string
  examCaseId?: string
  search?: string
}

export interface EnterDiagnosticOrderResultRequest {
  resultNumeric: number | null
  resultText: string | null
  resultDetailsJson: string | null
  abnormalFlag: string | null
  attachmentUrl: string | null
  rowVersion: number
  practitionerId?: string | null
  reason?: string | null
}

export interface CancelDiagnosticOrderRequest {
  cancelReason: string
  rowVersion?: number | null
}

export interface PanelJsonMetricRow {
  key: string
  value: string
  unit: string
  refRange: string
  flag: ClinicalAbnormalFlag
}

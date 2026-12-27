import type {
  CaseBillingStatus,
  ExamCaseStatus,
  ExamMode,
  ExamPurposeType,
  PatientGender,
  StationOrderSource,
  StationStatus,
} from '../../shared/constants/domain'
import type { ClinicalParameterObservationDto } from '../clinical/types'
import type { DiagnosticOrderSummaryDto, PatientDto } from '../reception/types'
import type { VitalSignsDto } from '../vitals/types'

export interface ConclusionQueueItemDto {
  examCaseId: string
  caseCode: string
  patientId: string
  patientFullName: string
  citizenId: string
  dateOfBirth: string
  gender: PatientGender
  examMode: ExamMode
  purposeType: ExamPurposeType
  servicePackageName: string | null
  corporateContractCode: string | null
  status: ExamCaseStatus
  currentVersionNo: number
  currentFinalClassification: number | null
  suggestedClassification: number | null
  isClassificationApplicable: boolean
  abnormalHighlightCount: number
  amendmentHasChanges: boolean
  pendingAmendmentReason: string | null
  registeredAt: string
  concludedAt: string | null
  rowVersion: number
}

export interface GetConclusionsQueueParams {
  status?: string
  purposeType?: string
  corporateContractId?: string
  search?: string
}

export interface MissingStationReadinessDto {
  stationId: string
  specialtyId: string
  specialtyCode: string
  specialtyName: string
  status: StationStatus
}

export interface MissingDiagnosticReadinessDto {
  orderId: string
  diagnosticServiceId: string
  serviceCode: string
  serviceName: string
  status: string
}

export interface CaseReadinessDto {
  examCaseId: string
  caseCode: string
  caseStatus: string
  isReady: boolean
  requiresVitals: boolean
  hasValidVitalSigns: boolean
  missingVitals: boolean
  totalRequiredStations: number
  completedOrExemptedRequiredStations: number
  missingStations: MissingStationReadinessDto[]
  totalRequiredDiagnostics: number
  resultedRequiredDiagnostics: number
  missingDiagnostics: MissingDiagnosticReadinessDto[]
  missingSummary: string[]
}

export interface ClassificationSourceDto {
  sourceType: string
  sourceId: string
  sourceCode: string
  sourceName: string
  classification: number
  conclusionSummary: string | null
}

export interface AbnormalHighlightDto {
  sourceType: string
  code: string
  label: string
  valueDisplay: string
  abnormalFlag: string
  sourceName: string | null
}

export interface HealthClassificationEvaluationDto {
  strategyName: string
  isClassificationApplicable: boolean
  suggestedClassification: number | null
  skipReason: string | null
  physicalClassification: number | null
  maxSpecialtyClassification: number | null
  decidingSources: ClassificationSourceDto[]
  abnormalHighlights: AbnormalHighlightDto[]
}

export interface ExamCaseReadinessEvaluationDto {
  readiness: CaseReadinessDto
  ruleEvaluation: HealthClassificationEvaluationDto
}

export interface ConclusionVersionDto {
  id: string
  examCaseId: string
  versionNo: number
  isCurrent: boolean
  supersedesId: string | null
  suggestedClassification: number | null
  finalClassification: number | null
  overrideReason: string | null
  currentDiseasesSummary: string | null
  recommendations: string | null
  structuredConclusionJson: string | null
  amendmentReason: string | null
  ruleEvaluationSnapshotJson: string
  concludedBy: string
  concludedByName: string | null
  concludedByLicenseNumber: string | null
  approvedBy: string | null
  approvedByName: string | null
  concludedAt: string
}

export interface ConclusionReviewStationDto {
  id: string
  specialtyId: string
  parentSpecialtyId: string | null
  specialtyCode: string
  specialtyName: string
  orderSource: StationOrderSource
  isRequired: boolean
  allowExemption: boolean
  status: StationStatus
  exemptionReason: string | null
  specialtyConclusion: string | null
  specialtyClassification: number | null
  hasAbnormalFinding: boolean
  practitionerId: string | null
  practitionerName: string | null
  practitionerLicenseNumber: string | null
  completedAt: string | null
  parameters: ClinicalParameterObservationDto[]
}

export interface ExamCaseConclusionReviewDto {
  examCaseId: string
  caseCode: string
  patientId: string
  patientSnapshotJson: string
  livePatient: PatientDto
  guardianSnapshotJson: string | null
  portraitImageUrl: string | null
  templateVersionId: string
  templateFormCode: string
  templateTitle: string
  conclusionMode: string
  servicePackageId: string | null
  servicePackageName: string | null
  corporateContractId: string | null
  corporateContractCode: string | null
  corporateCompanyName: string | null
  examMode: ExamMode
  purposeType: ExamPurposeType
  requiresVitals: boolean
  subjectCategory: string | null
  paymentSource: string | null
  examReason: string | null
  medicalHistoryJson: string
  historyDeclaredAt: string | null
  billingStatus: CaseBillingStatus
  status: ExamCaseStatus
  pendingAmendmentReason: string | null
  amendmentOpenedBy: string | null
  amendmentOpenedAt: string | null
  amendmentHasChanges: boolean
  registeredAt: string
  concludedAt: string | null
  validUntilDate: string | null
  rowVersion: number
  vitalSigns: VitalSignsDto | null
  stations: ConclusionReviewStationDto[]
  diagnosticOrders: DiagnosticOrderSummaryDto[]
  readiness: CaseReadinessDto
  ruleEvaluation: HealthClassificationEvaluationDto
  conclusionVersions: ConclusionVersionDto[]
}

export interface ConcludeExamCaseRequest {
  finalClassification: number | null
  overrideReason: string | null
  currentDiseasesSummary: string | null
  recommendations: string | null
  structuredConclusionJson: string | null
  validUntilDate: string | null
  rowVersion: number
  practitionerId?: string | null
  approvedByPractitionerId?: string | null
}

export interface OpenExamCaseAmendmentRequest {
  amendmentReason: string
  rowVersion?: number | null
  practitionerId?: string | null
}

export interface OpenExamCaseAmendmentResultDto {
  examCaseId: string
  caseCode: string
  status: ExamCaseStatus
  pendingAmendmentReason: string
  amendmentOpenedBy: string
  amendmentOpenedAt: string
  amendmentHasChanges: boolean
  rowVersion: number
}

export interface ExamCaseAuditLogDto {
  id: number
  actorUserId: string
  actorRoles: string[]
  action: string
  entitySchema: string
  entityName: string
  entityId: string
  reason: string | null
  beforeSnapshot: string | null
  afterSnapshot: string | null
  traceId: string | null
  ipAddress: string | null
  occurredAt: string
}

export interface PatientHistoryConclusionSummaryDto {
  id: string
  versionNo: number
  isCurrent: boolean
  supersedesId: string | null
  suggestedClassification: number | null
  finalClassification: number | null
  overrideReason: string | null
  currentDiseasesSummary: string | null
  recommendations: string | null
  amendmentReason: string | null
  concludedBy: string
  concludedByName: string | null
  concludedAt: string
}

export interface PatientExamHistoryItemDto {
  examCaseId: string
  caseCode: string
  registeredAt: string
  concludedAt: string | null
  validUntilDate: string | null
  examMode: ExamMode
  purposeType: ExamPurposeType
  status: ExamCaseStatus
  servicePackageName: string | null
  corporateContractCode: string | null
  historicalWorkplaceName: string | null
  historicalAddress: string | null
  bmi: number | null
  systolicBp: number | null
  diastolicBp: number | null
  finalClassification: number | null
  conclusionVersionCount: number
  abnormalSummaries: string[]
  conclusionVersions: PatientHistoryConclusionSummaryDto[]
}

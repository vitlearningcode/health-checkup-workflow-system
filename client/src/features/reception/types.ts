import type {
  CaseBillingStatus,
  CitizenIdType,
  DiagnosticOrderStatus,
  ExamCaseStatus,
  ExamMode,
  ExamPurposeType,
  PatientGender,
  StationOrderSource,
  StationStatus,
} from '../../shared/constants/domain'

export interface PatientDto {
  id: string
  citizenIdType: CitizenIdType
  nationalityCode: string
  citizenId: string
  citizenIdIssuedDate: string | null
  citizenIdIssuedPlace: string | null
  fullName: string
  dateOfBirth: string
  gender: PatientGender
  ethnicity: string | null
  bloodType: string | null
  phoneNumber: string | null
  currentProvince: string | null
  currentWard: string | null
  currentStreetAddress: string | null
  occupation: string | null
  workplaceName: string | null
  latestPortraitUrl: string | null
  createdAt: string
  updatedAt: string
}

export interface ListPatientsParams {
  search?: string
  citizenId?: string
  fullName?: string
  phoneNumber?: string
}

export interface UpsertPatientRequest {
  citizenIdType: CitizenIdType
  nationalityCode: string
  citizenId: string
  citizenIdIssuedDate: string | null
  citizenIdIssuedPlace: string | null
  fullName: string
  dateOfBirth: string
  gender: PatientGender
  ethnicity: string | null
  bloodType: string | null
  phoneNumber: string | null
  currentProvince: string
  currentWard: string
  currentStreetAddress: string | null
  occupation: string | null
  workplaceName: string | null
  latestPortraitUrl: string | null
}

export interface PatientSnapshotDto {
  citizenIdType: string
  nationalityCode: string
  citizenId: string
  citizenIdIssuedDate: string | null
  citizenIdIssuedPlace: string | null
  fullName: string
  dateOfBirth: string
  gender: PatientGender
  ethnicity: string | null
  bloodType: string | null
  phoneNumber: string | null
  currentProvince: string | null
  currentWard: string | null
  currentStreetAddress: string | null
  occupation: string | null
  workplaceName: string | null
}

export interface GuardianSnapshotDto {
  fullName: string
  relationship: string
  citizenId: string | null
  phoneNumber: string | null
}

export interface FamilyHistoryDto {
  hasDisease: boolean
  details: string | null
}

export interface CurrentTreatmentDto {
  isUnderTreatment: boolean
  details: string | null
}

export interface PersonalMedicalChecklistDto {
  q01_illness_or_injury_5y: boolean
  q02_neuro_or_head_injury: boolean
  q03_eye_disease_or_low_vision: boolean
  q04_ear_hearing_balance: boolean
  q05_heart_disease_mi: boolean
  q06_cardiac_surgery_intervention: boolean
  q07_hypertension: boolean
  q08_dyspnea: boolean
  q09_lung_asthma_copd_bronchitis: boolean
  q10_kidney_dialysis: boolean
  q11_alcohol_addiction: boolean
  q12_diabetes_hyperglycemia: boolean
  q13_psychiatric_disorder: boolean
  q14_consciousness_disorder: boolean
  q15_syncope_dizziness: boolean
  q16_digestive_disease: boolean
  q17_sleep_disorder_apnea: boolean
  q18_stroke_paralysis: boolean
  q19_spine_disease_injury: boolean
  q20_frequent_alcohol_use: boolean
  q21_drug_substance_use: boolean
  q22_other_disease: boolean
}

export type PersonalChecklistKey = keyof PersonalMedicalChecklistDto

export interface MedicalHistoryPayloadDto {
  schemaVersion: string
  familyHistory: FamilyHistoryDto
  personalChecklist: PersonalMedicalChecklistDto
  otherDiseaseDetails: string | null
  currentTreatment: CurrentTreatmentDto
  obstetricHistory: string | null
}

export interface StationExecutionDto {
  id: string
  examCaseId: string
  specialtyId: string
  specialtyCode: string
  specialtyName: string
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
  startedAt: string | null
  completedAt: string | null
}

export interface DiagnosticOrderSummaryDto {
  id: string
  examCaseId: string
  orderedFromStationId: string | null
  diagnosticServiceId: string
  serviceCode: string
  category: string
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
  abnormalFlag: string
  attachmentUrl: string | null
  orderedBy: string
  orderedAt: string
  resultedBy: string | null
  resultedAt: string | null
}

export interface ExamCaseListItemDto {
  id: string
  caseCode: string
  patientId: string
  patientFullName: string
  citizenId: string
  dateOfBirth: string
  gender: PatientGender
  phoneNumber: string | null
  templateVersionId: string
  templateFormCode: string
  servicePackageId: string | null
  servicePackageName: string | null
  corporateContractId: string | null
  examMode: ExamMode
  purposeType: ExamPurposeType
  requiresVitals: boolean
  billingStatus: CaseBillingStatus
  status: ExamCaseStatus
  packagePriceSnapshot: number
  extraStationsAmount: number
  extraDiagnosticsAmount: number
  totalAmount: number
  registeredAt: string
}

export interface ExamCaseDetailDto {
  id: string
  caseCode: string
  patientId: string
  patientSnapshotJson: string
  guardianSnapshotJson: string | null
  portraitImageUrl: string | null
  templateVersionId: string
  templateFormCode: string
  templateTitle: string
  servicePackageId: string | null
  servicePackageName: string | null
  corporateContractId: string | null
  examMode: ExamMode
  purposeType: ExamPurposeType
  requiresVitals: boolean
  subjectCategory: string | null
  paymentSource: string | null
  examReason: string | null
  medicalHistoryJson: string
  historyDeclaredAt: string | null
  consentAccepted: boolean
  packagePriceSnapshot: number
  extraStationsAmount: number
  extraDiagnosticsAmount: number
  totalAmount: number
  billingStatus: CaseBillingStatus
  status: ExamCaseStatus
  cancelReason: string | null
  registeredBy: string
  registeredAt: string
  concludedAt: string | null
  validUntilDate: string | null
  rowVersion: number
  stations: StationExecutionDto[]
  diagnosticOrders: DiagnosticOrderSummaryDto[]
}

export interface ListExamCasesParams {
  status?: string
  examMode?: string
  purposeType?: string
  billingStatus?: string
  corporateContractId?: string
  search?: string
}

export interface RegisterIndividualExamCaseRequest {
  patientId: string
  purposeType: ExamPurposeType
  servicePackageId: string | null
  extraSpecialtyIds: string[]
  extraDiagnosticServiceIds: string[]
  requiresVitals: boolean | null
  subjectCategory: string | null
  paymentSource: string | null
  examReason: string | null
  guardianSnapshot: GuardianSnapshotDto | null
  portraitImageUrl: string | null
  medicalHistory: MedicalHistoryPayloadDto | null
  consentAccepted: boolean
}

export interface CancelExamCaseRequest {
  cancelReason: string
}

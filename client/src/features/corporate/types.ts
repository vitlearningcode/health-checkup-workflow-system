import type {
  BatchImportJobStatus,
  BatchImportRowStatus,
  CaseBillingStatus,
  CorporateContractStatus,
  ExamCaseStatus,
  PatientGender,
} from '../../shared/constants/domain'
import type { MedicalHistoryPayloadDto } from '../reception/types'

export interface CorporateContractDto {
  id: string
  contractCode: string
  companyName: string
  taxCode: string
  contactPerson: string
  contactPhone: string
  defaultPackageMaleId: string
  defaultPackageMaleCode: string
  defaultPackageMaleName: string
  defaultPackageFemaleId: string
  defaultPackageFemaleCode: string
  defaultPackageFemaleName: string
  expectedHeadcount: number
  startDate: string
  endDate: string
  status: CorporateContractStatus
  rowVersion: number
  createdAt: string
}

export interface ListCorporateContractsParams {
  status?: string
  search?: string
}

export interface UpsertCorporateContractRequest {
  contractCode: string
  companyName: string
  taxCode: string
  contactPerson: string
  contactPhone: string
  defaultPackageMaleId: string
  defaultPackageFemaleId: string
  expectedHeadcount: number
  startDate: string
  endDate: string
  status: CorporateContractStatus
}

export interface BatchRowValidationErrorDto {
  field: string
  message: string
}

export interface BatchRowRawPayload {
  citizenId: string | null
  fullName: string | null
  dob: string | null
  dateOfBirthRaw: string | null
  gender: string | null
  genderRaw: string | null
  phoneNumber: string | null
  currentProvince: string | null
  currentWard: string | null
  currentStreetAddress: string | null
  occupation: string | null
}

export interface BatchImportRowDto {
  id: string
  rowNumber: number
  rawPayloadJson: string
  status: BatchImportRowStatus
  validationErrorsJson: string | null
  createdExamCaseId: string | null
}

export interface BatchImportJobDto {
  id: string
  corporateContractId: string
  contractCode: string
  fileName: string
  fileHashSha256: string
  totalRows: number
  validRows: number
  invalidRows: number
  skippedRows: number
  importedRows: number
  status: BatchImportJobStatus
  uploadedBy: string
  createdAt: string
  rows: BatchImportRowDto[]
}

export interface CorporateCheckInQueueItemDto {
  examCaseId: string
  caseCode: string
  patientId: string
  fullName: string
  citizenId: string
  dateOfBirth: string
  gender: PatientGender
  phoneNumber: string | null
  servicePackageId: string | null
  servicePackageName: string | null
  packagePriceSnapshot: number
  billingStatus: CaseBillingStatus
  status: ExamCaseStatus
  registeredAt: string
  historyDeclaredAt: string | null
}

export interface GetCorporateCheckInQueueParams {
  search?: string
  checkedIn?: boolean
}

export interface CheckInCorporateCaseRequest {
  medicalHistory: MedicalHistoryPayloadDto | null
  portraitImageUrl: string | null
}

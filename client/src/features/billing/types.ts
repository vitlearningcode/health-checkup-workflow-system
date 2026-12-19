import type {
  ExamPurposeType,
  IntakePaymentMethod,
  PatientGender,
  PaymentMethod,
  PaymentStatus,
} from '../../shared/constants/domain'

export interface PendingBillingCaseDto {
  examCaseId: string
  caseCode: string
  patientId: string
  patientFullName: string
  citizenId: string
  dateOfBirth: string
  gender: PatientGender
  phoneNumber: string | null
  purposeType: ExamPurposeType
  servicePackageId: string | null
  servicePackageName: string | null
  packagePriceSnapshot: number
  extraStationsAmount: number
  extraDiagnosticsAmount: number
  totalAmount: number
  registeredAt: string
}

export interface BillingPaymentDto {
  id: string
  examCaseId: string
  receiptCode: string
  paymentMethod: PaymentMethod
  amount: number
  status: PaymentStatus
  confirmedBy: string
  confirmedAt: string
}

export interface ListPendingBillingCasesParams {
  search?: string
}

export interface ListBillingPaymentsParams {
  examCaseId?: string
  paymentMethod?: string
  search?: string
}

export interface ConfirmPaymentRequest {
  examCaseId: string
  paymentMethod: IntakePaymentMethod
  amount?: number | null
}

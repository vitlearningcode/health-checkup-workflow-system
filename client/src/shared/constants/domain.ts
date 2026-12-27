export const KSK_ROLES = [
  'ADMIN',
  'RECEPTIONIST',
  'CASHIER',
  'NURSE',
  'SPECIALTY_DOCTOR',
  'LAB_TECH',
  'DIAGNOSTIC_DOCTOR',
  'CONCLUDING_DOCTOR',
  'CLINICAL_DIRECTOR',
] as const

export type KskRole = (typeof KSK_ROLES)[number]

export const ROLE_LABELS: Record<KskRole, string> = {
  ADMIN: 'Quản trị hệ thống',
  RECEPTIONIST: 'Lễ tân tiếp đón',
  CASHIER: 'Thu ngân',
  NURSE: 'Điều dưỡng thể lực',
  SPECIALTY_DOCTOR: 'Bác sĩ chuyên khoa',
  LAB_TECH: 'KTV Cận lâm sàng',
  DIAGNOSTIC_DOCTOR: 'Bác sĩ Cận lâm sàng',
  CONCLUDING_DOCTOR: 'Bác sĩ kết luận KSK',
  CLINICAL_DIRECTOR: 'Lãnh đạo chuyên môn',
}

export function getRoleLabel(role: string): string {
  if (role in ROLE_LABELS) {
    return ROLE_LABELS[role as KskRole]
  }
  return role
}

export const DIAGNOSTIC_CATEGORIES = [
  'HEMATOLOGY',
  'BIOCHEMISTRY',
  'URINALYSIS',
  'IMAGING',
] as const

export type DiagnosticCategory = (typeof DIAGNOSTIC_CATEGORIES)[number]

export const DIAGNOSTIC_CATEGORY_LABELS: Record<DiagnosticCategory, string> = {
  HEMATOLOGY: 'Huyết học',
  BIOCHEMISTRY: 'Hóa sinh máu',
  URINALYSIS: 'Nước tiểu',
  IMAGING: 'CĐHA & Thăm dò chức năng',
}

export const DIAGNOSTIC_RESULT_DATA_TYPES = [
  'NUMERIC',
  'TEXT',
  'ENUM',
  'PANEL_JSON',
] as const

export type DiagnosticResultDataType = (typeof DIAGNOSTIC_RESULT_DATA_TYPES)[number]

export const DIAGNOSTIC_RESULT_DATA_TYPE_LABELS: Record<DiagnosticResultDataType, string> = {
  NUMERIC: 'Định lượng (Số)',
  TEXT: 'Mô tả / Nhận định (Văn bản)',
  ENUM: 'Danh mục lựa chọn',
  PANEL_JSON: 'Bảng đa thông số',
}

export const TEMPLATE_STATUSES = ['DRAFT', 'ACTIVE', 'RETIRED'] as const
export type TemplateStatus = (typeof TEMPLATE_STATUSES)[number]

export const TEMPLATE_STATUS_LABELS: Record<TemplateStatus, string> = {
  DRAFT: 'Bản nháp',
  ACTIVE: 'Đang áp dụng',
  RETIRED: 'Ngừng áp dụng',
}

export const CONCLUSION_MODES = [
  'CLASSIFICATION_1_5',
  'DRIVER_FITNESS',
  'SPECIALTY_ONLY',
  'PEDIATRIC_UNDER_6',
  'PSYCHIATRIC_ICD10',
] as const

export type ConclusionMode = (typeof CONCLUSION_MODES)[number]

export const CONCLUSION_MODE_LABELS: Record<ConclusionMode, string> = {
  CLASSIFICATION_1_5: 'Phân loại sức khỏe Loại I – V (Mẫu 03)',
  DRIVER_FITNESS: 'Đủ điều kiện sức khỏe lái xe',
  SPECIALTY_ONLY: 'Kết luận theo chuyên khoa (Khám theo yêu cầu)',
  PEDIATRIC_UNDER_6: 'Đánh giá sức khỏe trẻ em dưới 6 tuổi',
  PSYCHIATRIC_ICD10: 'Chuyên khoa Tâm thần (Mã ICD-10)',
}

export const CLINICAL_PARAMETER_DATA_TYPES = [
  'NUMERIC',
  'TEXT',
  'BOOLEAN',
  'ENUM',
] as const

export type ClinicalParameterDataType = (typeof CLINICAL_PARAMETER_DATA_TYPES)[number]

export const CLINICAL_PARAMETER_DATA_TYPE_LABELS: Record<ClinicalParameterDataType, string> = {
  NUMERIC: 'Số định lượng',
  TEXT: 'Văn bản mô tả',
  BOOLEAN: 'Đúng / Sai',
  ENUM: 'Danh mục lựa chọn',
}

export const APPLICABLE_GENDERS = ['ALL', 'MALE', 'FEMALE'] as const
export type ApplicableGender = (typeof APPLICABLE_GENDERS)[number]

export const APPLICABLE_GENDER_LABELS: Record<ApplicableGender, string> = {
  ALL: 'Cả hai giới',
  MALE: 'Chỉ Nam',
  FEMALE: 'Chỉ Nữ',
}

export const EXAM_PURPOSE_TYPES = [
  'STUDY_OR_WORK',
  'PERIODIC',
  'ON_DEMAND',
  'DRIVER_LICENSE',
  'PSYCHIATRIC',
] as const

export type ExamPurposeType = (typeof EXAM_PURPOSE_TYPES)[number]

export const EXAM_PURPOSE_LABELS: Record<ExamPurposeType, string> = {
  STUDY_OR_WORK: 'Đi học / Đi làm (Mẫu 03)',
  PERIODIC: 'Khám sức khỏe định kỳ',
  ON_DEMAND: 'Khám theo yêu cầu',
  DRIVER_LICENSE: 'Khám sức khỏe lái xe',
  PSYCHIATRIC: 'Khám chuyên khoa tâm thần',
}

export const SERVICE_PACKAGE_ITEM_TYPES = [
  'CLINICAL_SPECIALTY',
  'DIAGNOSTIC_SERVICE',
] as const

export type ServicePackageItemType = (typeof SERVICE_PACKAGE_ITEM_TYPES)[number]

export const SERVICE_PACKAGE_ITEM_TYPE_LABELS: Record<ServicePackageItemType, string> = {
  CLINICAL_SPECIALTY: 'Chuyên khoa lâm sàng',
  DIAGNOSTIC_SERVICE: 'Dịch vụ Cận lâm sàng',
}

// ===== Phase 3A: Reception, Upfront Intake Billing & Corporate Contracts =====

export const CITIZEN_ID_TYPES = ['CCCD', 'PERSONAL_ID', 'PASSPORT'] as const
export type CitizenIdType = (typeof CITIZEN_ID_TYPES)[number]

export const CITIZEN_ID_TYPE_LABELS: Record<CitizenIdType, string> = {
  CCCD: 'CCCD (12 số)',
  PERSONAL_ID: 'Số định danh cá nhân (12 số)',
  PASSPORT: 'Hộ chiếu',
}

export const PATIENT_GENDERS = ['MALE', 'FEMALE'] as const
export type PatientGender = (typeof PATIENT_GENDERS)[number]

export const PATIENT_GENDER_LABELS: Record<PatientGender, string> = {
  MALE: 'Nam',
  FEMALE: 'Nữ',
}

export const BLOOD_TYPES = [
  'A+',
  'A-',
  'B+',
  'B-',
  'AB+',
  'AB-',
  'O+',
  'O-',
  'A',
  'B',
  'AB',
  'O',
] as const
export type BloodType = (typeof BLOOD_TYPES)[number]

export const EXAM_MODES = ['INDIVIDUAL', 'CORPORATE_BATCH'] as const
export type ExamMode = (typeof EXAM_MODES)[number]

export const EXAM_MODE_LABELS: Record<ExamMode, string> = {
  INDIVIDUAL: 'Khám cá nhân',
  CORPORATE_BATCH: 'Khám đoàn hợp đồng',
}

export const EXAM_CASE_STATUSES = [
  'REGISTERED',
  'IN_PROGRESS',
  'READY_FOR_CONCLUSION',
  'CONCLUDED_LOCKED',
  'AMENDED',
  'CANCELLED',
] as const
export type ExamCaseStatus = (typeof EXAM_CASE_STATUSES)[number]

export const EXAM_CASE_STATUS_LABELS: Record<ExamCaseStatus, string> = {
  REGISTERED: 'Đã tiếp nhận',
  IN_PROGRESS: 'Đang khám',
  READY_FOR_CONCLUSION: 'Chờ kết luận',
  CONCLUDED_LOCKED: 'Đã khóa sổ',
  AMENDED: 'Đang đính chính',
  CANCELLED: 'Đã hủy',
}

export const CASE_BILLING_STATUSES = ['UNPAID', 'PAID', 'CONTRACT_DEBT'] as const
export type CaseBillingStatus = (typeof CASE_BILLING_STATUSES)[number]

export const CASE_BILLING_STATUS_LABELS: Record<CaseBillingStatus, string> = {
  UNPAID: 'Chờ thanh toán đầu vào',
  PAID: 'Đã thanh toán',
  CONTRACT_DEBT: 'Công nợ hợp đồng',
}

export const STATION_ORDER_SOURCES = [
  'PACKAGE_MANDATORY',
  'ON_DEMAND_SELECTED',
  'DOCTOR_SUPPLEMENTAL',
] as const
export type StationOrderSource = (typeof STATION_ORDER_SOURCES)[number]

export const STATION_ORDER_SOURCE_LABELS: Record<StationOrderSource, string> = {
  PACKAGE_MANDATORY: 'Trong gói khám',
  ON_DEMAND_SELECTED: 'Chọn thêm khi tiếp nhận',
  DOCTOR_SUPPLEMENTAL: 'Chỉ định bổ sung',
}

export const STATION_STATUSES = ['PENDING', 'IN_PROGRESS', 'COMPLETED', 'EXEMPTED'] as const
export type StationStatus = (typeof STATION_STATUSES)[number]

export const STATION_STATUS_LABELS: Record<StationStatus, string> = {
  PENDING: 'Chờ khám',
  IN_PROGRESS: 'Đang khám',
  COMPLETED: 'Hoàn tất',
  EXEMPTED: 'Miễn khám',
}

export const DIAGNOSTIC_ORDER_STATUSES = [
  'ORDERED',
  'IN_PROGRESS',
  'RESULTED',
  'CANCELLED',
] as const
export type DiagnosticOrderStatus = (typeof DIAGNOSTIC_ORDER_STATUSES)[number]

export const DIAGNOSTIC_ORDER_STATUS_LABELS: Record<DiagnosticOrderStatus, string> = {
  ORDERED: 'Chờ thực hiện',
  IN_PROGRESS: 'Đang thực hiện',
  RESULTED: 'Đã có kết quả',
  CANCELLED: 'Đã hủy',
}

export const PAYMENT_METHODS = ['CASH', 'BANK_TRANSFER', 'CORPORATE_DEBT'] as const
export type PaymentMethod = (typeof PAYMENT_METHODS)[number]

export const INTAKE_PAYMENT_METHODS = ['CASH', 'BANK_TRANSFER'] as const
export type IntakePaymentMethod = (typeof INTAKE_PAYMENT_METHODS)[number]

export const PAYMENT_METHOD_LABELS: Record<PaymentMethod, string> = {
  CASH: 'Tiền mặt',
  BANK_TRANSFER: 'Chuyển khoản',
  CORPORATE_DEBT: 'Công nợ hợp đồng đoàn',
}

export const PAYMENT_STATUSES = ['CONFIRMED', 'VOIDED'] as const
export type PaymentStatus = (typeof PAYMENT_STATUSES)[number]

export const PAYMENT_STATUS_LABELS: Record<PaymentStatus, string> = {
  CONFIRMED: 'Đã xác nhận',
  VOIDED: 'Đã hủy',
}

export const CORPORATE_CONTRACT_STATUSES = [
  'DRAFT',
  'ACTIVE',
  'COMPLETED',
  'CANCELLED',
] as const
export type CorporateContractStatus = (typeof CORPORATE_CONTRACT_STATUSES)[number]

export const CORPORATE_CONTRACT_STATUS_LABELS: Record<CorporateContractStatus, string> = {
  DRAFT: 'Bản nháp',
  ACTIVE: 'Đang hiệu lực',
  COMPLETED: 'Đã hoàn tất',
  CANCELLED: 'Đã hủy',
}

export const BATCH_IMPORT_JOB_STATUSES = [
  'UPLOADED',
  'VALIDATED',
  'PARTIALLY_IMPORTED',
  'COMPLETED',
  'FAILED',
  'CANCELLED',
] as const
export type BatchImportJobStatus = (typeof BATCH_IMPORT_JOB_STATUSES)[number]

export const BATCH_IMPORT_JOB_STATUS_LABELS: Record<BatchImportJobStatus, string> = {
  UPLOADED: 'Đã tải lên',
  VALIDATED: 'Đã kiểm tra',
  PARTIALLY_IMPORTED: 'Import một phần',
  COMPLETED: 'Hoàn tất import',
  FAILED: 'Thất bại',
  CANCELLED: 'Đã hủy',
}

export const BATCH_IMPORT_ROW_STATUSES = [
  'VALID',
  'INVALID',
  'IMPORTED',
  'SKIPPED_DUPLICATE',
] as const
export type BatchImportRowStatus = (typeof BATCH_IMPORT_ROW_STATUSES)[number]

export const BATCH_IMPORT_ROW_STATUS_LABELS: Record<BatchImportRowStatus, string> = {
  VALID: 'Hợp lệ',
  INVALID: 'Lỗi dữ liệu',
  IMPORTED: 'Đã tạo hồ sơ',
  SKIPPED_DUPLICATE: 'Trùng lặp (Bỏ qua)',
}

export type SemanticBadgeVariant = 'active' | 'draft' | 'retired' | 'danger' | 'teal' | 'neutral'

export function getExamCaseStatusBadgeVariant(status: string): SemanticBadgeVariant {
  switch (status) {
    case 'REGISTERED':
      return 'draft'
    case 'IN_PROGRESS':
      return 'teal'
    case 'READY_FOR_CONCLUSION':
      return 'active'
    case 'CONCLUDED_LOCKED':
      return 'active'
    case 'AMENDED':
      return 'draft'
    case 'CANCELLED':
      return 'danger'
    default:
      return 'neutral'
  }
}

export function getBillingStatusBadgeVariant(status: string): SemanticBadgeVariant {
  switch (status) {
    case 'UNPAID':
      return 'draft'
    case 'PAID':
      return 'active'
    case 'CONTRACT_DEBT':
      return 'teal'
    default:
      return 'neutral'
  }
}

export function getCorporateContractStatusBadgeVariant(status: string): SemanticBadgeVariant {
  switch (status) {
    case 'DRAFT':
      return 'draft'
    case 'ACTIVE':
      return 'active'
    case 'COMPLETED':
      return 'teal'
    case 'CANCELLED':
      return 'retired'
    default:
      return 'neutral'
  }
}

export function getBatchJobStatusBadgeVariant(status: string): SemanticBadgeVariant {
  switch (status) {
    case 'UPLOADED':
      return 'neutral'
    case 'VALIDATED':
      return 'teal'
    case 'PARTIALLY_IMPORTED':
      return 'draft'
    case 'COMPLETED':
      return 'active'
    case 'FAILED':
      return 'danger'
    case 'CANCELLED':
      return 'retired'
    default:
      return 'neutral'
  }
}

export function getBatchRowStatusBadgeVariant(status: string): SemanticBadgeVariant {
  switch (status) {
    case 'VALID':
      return 'active'
    case 'IMPORTED':
      return 'teal'
    case 'SKIPPED_DUPLICATE':
      return 'draft'
    case 'INVALID':
      return 'danger'
    default:
      return 'neutral'
  }
}

export function getStationStatusBadgeVariant(status: string): SemanticBadgeVariant {
  switch (status) {
    case 'COMPLETED':
      return 'active'
    case 'IN_PROGRESS':
      return 'teal'
    case 'EXEMPTED':
      return 'retired'
    case 'PENDING':
    default:
      return 'draft'
  }
}

export function getDiagnosticOrderStatusBadgeVariant(status: string): SemanticBadgeVariant {
  switch (status) {
    case 'RESULTED':
      return 'active'
    case 'IN_PROGRESS':
      return 'teal'
    case 'CANCELLED':
      return 'danger'
    case 'ORDERED':
    default:
      return 'draft'
  }
}

// ===== Phase 3B: Vitals, Parallel Specialty Exam & Diagnostics Worklist =====

export const CLINICAL_ABNORMAL_FLAGS = [
  'NORMAL',
  'LOW',
  'HIGH',
  'ABNORMAL',
  'CRITICAL',
] as const
export type ClinicalAbnormalFlag = (typeof CLINICAL_ABNORMAL_FLAGS)[number]

export const CLINICAL_ABNORMAL_FLAG_LABELS: Record<ClinicalAbnormalFlag, string> = {
  NORMAL: 'Bình thường',
  LOW: '↓ Thấp',
  HIGH: '↑ Cao',
  ABNORMAL: '! Bất thường',
  CRITICAL: '!! Nguy kịch',
}

export function getAbnormalFlagBadgeVariant(flag: string): SemanticBadgeVariant {
  switch (flag) {
    case 'LOW':
      return 'draft'
    case 'HIGH':
    case 'ABNORMAL':
    case 'CRITICAL':
      return 'danger'
    case 'NORMAL':
    default:
      return 'neutral'
  }
}

export const HEALTH_CLASSIFICATIONS = [1, 2, 3, 4, 5] as const
export type HealthClassification = (typeof HEALTH_CLASSIFICATIONS)[number]

export const HEALTH_CLASSIFICATION_LABELS: Record<HealthClassification, string> = {
  1: 'Loại I',
  2: 'Loại II',
  3: 'Loại III',
  4: 'Loại IV',
  5: 'Loại V',
}

export const HEALTH_CLASSIFICATION_DESCRIPTIONS: Record<HealthClassification, string> = {
  1: 'Rất khỏe',
  2: 'Khỏe',
  3: 'Trung bình',
  4: 'Yếu',
  5: 'Rất yếu',
}

export const HEALTH_CLASSIFICATION_FULL_LABELS: Record<HealthClassification, string> = {
  1: 'Loại I — Rất khỏe',
  2: 'Loại II — Khỏe',
  3: 'Loại III — Trung bình',
  4: 'Loại IV — Yếu',
  5: 'Loại V — Rất yếu',
}

export function getHealthClassificationBadgeVariant(
  classification: number | null | undefined,
): SemanticBadgeVariant {
  switch (classification) {
    case 1:
    case 2:
      return 'teal'
    case 3:
      return 'neutral'
    case 4:
      return 'draft'
    case 5:
      return 'danger'
    default:
      return 'neutral'
  }
}

export function formatConclusionVersionLabel(versionNo: number): string {
  return versionNo <= 1 ? 'Phiên bản 1' : `Bản đính chính ${versionNo}`
}

export function getExamCaseStatusLabel(status: string): string {
  return status in EXAM_CASE_STATUS_LABELS
    ? EXAM_CASE_STATUS_LABELS[status as ExamCaseStatus]
    : 'Không xác định'
}

export function getExamPurposeLabel(purpose: string): string {
  return purpose in EXAM_PURPOSE_LABELS
    ? EXAM_PURPOSE_LABELS[purpose as ExamPurposeType]
    : 'Khám sức khỏe'
}

export function getExamModeLabel(mode: string): string {
  return mode in EXAM_MODE_LABELS ? EXAM_MODE_LABELS[mode as ExamMode] : 'Khám cá nhân'
}

export function getStationOrderSourceLabel(source: string): string {
  return source in STATION_ORDER_SOURCE_LABELS
    ? STATION_ORDER_SOURCE_LABELS[source as StationOrderSource]
    : 'Chỉ định khám'
}

export function getStationStatusLabel(status: string): string {
  return status in STATION_STATUS_LABELS
    ? STATION_STATUS_LABELS[status as StationStatus]
    : 'Đang chờ'
}

export function getDiagnosticOrderStatusLabel(status: string): string {
  return status in DIAGNOSTIC_ORDER_STATUS_LABELS
    ? DIAGNOSTIC_ORDER_STATUS_LABELS[status as DiagnosticOrderStatus]
    : 'Đang chờ'
}

export function getDiagnosticCategoryLabel(category: string | null | undefined): string {
  if (!category) {
    return 'Cận lâm sàng'
  }
  return category in DIAGNOSTIC_CATEGORY_LABELS
    ? DIAGNOSTIC_CATEGORY_LABELS[category as DiagnosticCategory]
    : category
}

export function getCitizenIdTypeLabel(type: string | null | undefined): string {
  if (!type) {
    return 'CCCD'
  }
  return type in CITIZEN_ID_TYPE_LABELS ? CITIZEN_ID_TYPE_LABELS[type as CitizenIdType] : type
}

export function getClinicalSourceTypeLabel(sourceType: string): string {
  switch (sourceType) {
    case 'VITAL_SIGNS':
      return 'Thể lực & Sinh hiệu'
    case 'CLINICAL_STATION':
    case 'CLINICAL_OBSERVATION':
      return 'Khám chuyên khoa'
    case 'DIAGNOSTIC_ORDER':
      return 'Cận lâm sàng'
    default:
      return 'Hồ sơ khám'
  }
}

const RUNTIME_ENUM_REPLACEMENTS: readonly [RegExp, string][] = [
  [/\(HIGH\)/g, '(↑ Cao)'],
  [/\(LOW\)/g, '(↓ Thấp)'],
  [/\(ABNORMAL\)/g, '(! Bất thường)'],
  [/\(CRITICAL\)/g, '(!! Nguy kịch)'],
  [/\(REGISTERED\)/g, '(Đã tiếp nhận)'],
  [/\(IN_PROGRESS\)/g, '(Đang khám)'],
  [/\(READY_FOR_CONCLUSION\)/g, '(Chờ kết luận)'],
  [/\(CONCLUDED_LOCKED\)/g, '(Đã khóa sổ)'],
  [/\(AMENDED\)/g, '(Đang đính chính)'],
]

export function formatRuntimeClinicalText(text: string): string {
  let result = text
  for (const [pattern, replacement] of RUNTIME_ENUM_REPLACEMENTS) {
    result = result.replace(pattern, replacement)
  }
  return result
}

export const CLINICAL_ENUM_VALUE_LABELS: Record<string, string> = {
  NORMAL: 'Bình thường',
  ABNORMAL: 'Bất thường',
  POSITIVE: 'Dương tính',
  NEGATIVE: 'Âm tính',
  DIABETES: 'Đái tháo đường',
  PREDIABETES: 'Tiền đái tháo đường',
  HYPERTENSION: 'Tăng huyết áp',
  ARRHYTHMIA: 'Rối loạn nhịp',
  BRONCHITIS: 'Viêm phế quản',
  ASTHMA: 'Hen phế quản',
  GASTRITIS: 'Viêm dạ dày',
  FATTY_LIVER: 'Theo dõi gan nhiễm mỡ',
  UTI: 'Nhiễm khuẩn tiết niệu',
  STONE: 'Sỏi tiết niệu',
  THYROID: 'Bất thường tuyến giáp',
  SPINE_DEFORM: 'Cong vẹo / Thoái hóa cột sống',
  ARTHRITIS: 'Viêm khớp',
  VESTIBULAR: 'Rối loạn tiền đình',
  NEUROPATHY: 'Bệnh lý thần kinh ngoại biên',
  SLEEP_STRESS: 'Rối loạn giấc ngủ / Lo âu nhẹ',
  SPECIALIST_REQ: 'Cần khám chuyên khoa Tâm thần',
  POST_OP_STABLE: 'Sẹo mổ cũ ổn định',
  VARICOSE: 'Suy giãn tĩnh mạch',
  INFLAMMATION: 'Viêm nhiễm phụ khoa',
  PREGNANCY_NORMAL: 'Thai kỳ bình thường',
  RED_GREEN: 'Mù màu đỏ - xanh lục',
  TOTAL: 'Mù màu toàn bộ',
  DERMATITIS: 'Viêm da cơ địa / Dị ứng',
  FUNGAL: 'Nấm da',
  DNT: 'Đếm ngón tay (ĐNT)',
  BBT: 'Bóng bàn tay (BBT)',
  ST_POS: 'Sáng tối (+)',
  ST_NEG: 'Sáng tối (-)',
  OTHER: 'Bất thường khác',
}

export function getClinicalEnumValueLabel(code: string | null | undefined): string | null {
  if (!code) {
    return null
  }
  const trimmed = code.trim()
  if (trimmed === '') {
    return null
  }
  return CLINICAL_ENUM_VALUE_LABELS[trimmed] ?? null
}

export const AUDIT_ACTION_LABELS: Record<string, string> = {
  CREATE_CASE: 'Tiếp nhận hồ sơ khám',
  REGISTER_INDIVIDUAL_CASE: 'Tiếp nhận hồ sơ khám cá nhân',
  CANCEL_CASE: 'Hủy hồ sơ khám',
  CONFIRM_PAYMENT: 'Xác nhận thanh toán đầu vào',
  CONFIRM_GATEKEEPING_PAYMENT: 'Xác nhận thanh toán đầu vào',
  CHECK_IN: 'Tiếp đón ngày khám đoàn',
  CHECK_IN_CORPORATE_CASE: 'Tiếp đón ngày khám đoàn',
  COMMIT_CORPORATE_BATCH_IMPORT: 'Nhập danh sách nhân sự khám đoàn',
  CANCEL_BATCH_IMPORT: 'Hủy lô danh sách khám đoàn',
  UPDATE_VITAL_SIGNS: 'Cập nhật thể lực & sinh hiệu',
  AMEND_VITAL_SIGNS: 'Đính chính thể lực & sinh hiệu',
  AMEND_STATION_EXAM: 'Cập nhật kết quả khám chuyên khoa',
  EXEMPT_STATION: 'Miễn khám chuyên khoa',
  REOPEN_STATION: 'Mở lại trạm khám chuyên khoa',
  ADD_SUPPLEMENTAL_SERVICE: 'Thêm chỉ định bổ sung',
  ENTER_DIAGNOSTIC_RESULT: 'Trả kết quả cận lâm sàng',
  UPDATE_DIAGNOSTIC_RESULT: 'Cập nhật kết quả cận lâm sàng',
  CANCEL_DIAGNOSTIC_ORDER: 'Hủy phiếu cận lâm sàng',
  CONCLUDE_CASE: 'Chốt kết luận & khóa sổ hồ sơ',
  OPEN_AMENDMENT: 'Mở đính chính hồ sơ',
  CONCLUDE_AMENDMENT: 'Chốt bản đính chính & khóa sổ',
  TEMPLATE_ACTIVATED: 'Kích hoạt biểu mẫu khám',
}

export function getAuditActionLabel(action: string): string {
  return AUDIT_ACTION_LABELS[action] ?? 'Cập nhật hồ sơ nghiệp vụ'
}

export const AUDIT_ENTITY_LABELS: Record<string, string> = {
  exam_cases: 'Hồ sơ khám',
  vital_signs: 'Thể lực & Sinh hiệu',
  station_executions: 'Trạm khám chuyên khoa',
  diagnostic_orders: 'Phiếu cận lâm sàng',
  conclusion_versions: 'Phiên bản kết luận',
  payment_transactions: 'Giao dịch thanh toán',
  batch_import_jobs: 'Lô nhập danh sách đoàn',
  exam_template_versions: 'Phiên bản biểu mẫu',
}

export function getAuditEntityLabel(entityName: string): string {
  return AUDIT_ENTITY_LABELS[entityName] ?? 'Dữ liệu hồ sơ'
}

export const VITALS_ALLOWED_ROLES: readonly KskRole[] = [
  'NURSE',
  'SPECIALTY_DOCTOR',
  'CONCLUDING_DOCTOR',
  'CLINICAL_DIRECTOR',
  'ADMIN',
]

export const CLINICAL_STATION_ALLOWED_ROLES: readonly KskRole[] = [
  'SPECIALTY_DOCTOR',
  'CONCLUDING_DOCTOR',
  'CLINICAL_DIRECTOR',
  'ADMIN',
]

export const DIAGNOSTIC_QUEUE_ALLOWED_ROLES: readonly KskRole[] = [
  'LAB_TECH',
  'DIAGNOSTIC_DOCTOR',
  'SPECIALTY_DOCTOR',
  'CONCLUDING_DOCTOR',
  'CLINICAL_DIRECTOR',
  'ADMIN',
]

export const DIAGNOSTIC_RESULT_EDIT_ROLES: readonly KskRole[] = [
  'LAB_TECH',
  'DIAGNOSTIC_DOCTOR',
  'ADMIN',
]

// ===== Phase 4: Conclusions, Amendments, PDF, History & Management Dashboard =====

export const CONCLUSIONS_ALLOWED_ROLES: readonly KskRole[] = [
  'CONCLUDING_DOCTOR',
  'CLINICAL_DIRECTOR',
  'ADMIN',
]

export const AUDIT_LOGS_ALLOWED_ROLES: readonly KskRole[] = [
  'ADMIN',
  'CLINICAL_DIRECTOR',
  'CONCLUDING_DOCTOR',
  'RECEPTIONIST',
]

export const MAU03_PDF_ALLOWED_ROLES: readonly KskRole[] = [
  'ADMIN',
  'CLINICAL_DIRECTOR',
  'CONCLUDING_DOCTOR',
  'RECEPTIONIST',
]

export const PATIENT_HISTORY_ALLOWED_ROLES: readonly KskRole[] = [
  'RECEPTIONIST',
  'ADMIN',
  'NURSE',
  'SPECIALTY_DOCTOR',
  'CONCLUDING_DOCTOR',
  'CLINICAL_DIRECTOR',
]

export const CORPORATE_SUMMARY_EXPORT_ALLOWED_ROLES: readonly KskRole[] = [
  'ADMIN',
  'RECEPTIONIST',
  'CLINICAL_DIRECTOR',
  'CONCLUDING_DOCTOR',
  'CASHIER',
]

export const DASHBOARD_ALLOWED_ROLES: readonly KskRole[] = [
  'ADMIN',
  'CLINICAL_DIRECTOR',
  'CONCLUDING_DOCTOR',
  'RECEPTIONIST',
  'CASHIER',
]

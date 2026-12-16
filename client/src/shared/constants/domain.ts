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
  ENUM: 'Danh mục chọn (Enum)',
  PANEL_JSON: 'Bảng đa thông số (Panel JSON)',
}

export const TEMPLATE_STATUSES = ['DRAFT', 'ACTIVE', 'RETIRED'] as const
export type TemplateStatus = (typeof TEMPLATE_STATUSES)[number]

export const TEMPLATE_STATUS_LABELS: Record<TemplateStatus, string> = {
  DRAFT: 'Bản nháp (DRAFT)',
  ACTIVE: 'Đang áp dụng (ACTIVE)',
  RETIRED: 'Ngừng áp dụng (RETIRED)',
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
  NUMERIC: 'Số định lượng (NUMERIC)',
  TEXT: 'Văn bản mô tả (TEXT)',
  BOOLEAN: 'Đúng / Sai (BOOLEAN)',
  ENUM: 'Danh mục lựa chọn (ENUM)',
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

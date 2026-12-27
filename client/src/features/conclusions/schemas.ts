import { z } from 'zod'
import {
  getClinicalEnumValueLabel,
  getDiagnosticOrderStatusLabel,
  getStationStatusLabel,
} from '../../shared/constants/domain'
import type { CaseReadinessDto } from './types'

export const concludeExamCaseFormSchema = z.object({
  finalClassification: z.string(),
  overrideReason: z.string().max(1000, 'Lý do điều chỉnh tối đa 1.000 ký tự.'),
  currentDiseasesSummary: z.string().max(2000, 'Tóm tắt bệnh, tật tối đa 2.000 ký tự.'),
  recommendations: z.string().max(2000, 'Khuyến nghị / tư vấn tối đa 2.000 ký tự.'),
  validUntilDate: z
    .string()
    .refine((val) => val === '' || /^\d{4}-\d{2}-\d{2}$/.test(val), {
      message: 'Ngày hết hạn không hợp lệ.',
    }),
  practitionerId: z.string(),
})

export type ConcludeExamCaseFormValues = z.infer<typeof concludeExamCaseFormSchema>

export const openAmendmentFormSchema = z.object({
  amendmentReason: z
    .string()
    .trim()
    .min(10, 'Lý do mở đính chính phải có tối thiểu 10 ký tự.')
    .max(1000, 'Lý do mở đính chính tối đa 1.000 ký tự.'),
  practitionerId: z.string(),
})

export type OpenAmendmentFormValues = z.infer<typeof openAmendmentFormSchema>

/**
 * Constructs natural Vietnamese readiness warning messages strictly from structured DTO fields
 * (never renders Backend raw `missingSummary` strings that contain enum/table names).
 */
export function buildVietnameseReadinessItems(
  readiness: CaseReadinessDto,
  billingStatus: string,
): string[] {
  const items: string[] = []

  if (billingStatus === 'UNPAID') {
    items.push('Hồ sơ chưa hoàn tất xác nhận thanh toán đầu vào.')
  }

  if (readiness.caseStatus === 'REGISTERED') {
    items.push('Hồ sơ đang chờ mở khám, chưa chuyển vào luồng khám chuyên khoa.')
  } else if (readiness.caseStatus === 'CANCELLED') {
    items.push('Hồ sơ đã bị hủy, không thể ký kết luận.')
  }

  if (readiness.missingVitals) {
    items.push('Chưa ghi nhận đầy đủ chỉ số thể lực và sinh hiệu.')
  }

  for (const station of readiness.missingStations) {
    items.push(
      `Chưa hoàn tất chuyên khoa: ${station.specialtyName} (${getStationStatusLabel(station.status)}).`,
    )
  }

  for (const diag of readiness.missingDiagnostics) {
    items.push(
      `Chưa có kết quả cận lâm sàng: ${diag.serviceName} (${getDiagnosticOrderStatusLabel(diag.status)}).`,
    )
  }

  if (items.length === 0 && !readiness.isReady) {
    items.push('Hồ sơ chưa có hạng mục sinh hiệu, chuyên khoa hoặc cận lâm sàng hoàn tất.')
  }

  return items
}

export function resolveClinicalEnumDisplayValue(
  valueCode: string | null | undefined,
  enumOptionsJson: string | null | undefined,
): string {
  if (!valueCode) {
    return '—'
  }
  if (!enumOptionsJson) {
    return getClinicalEnumValueLabel(valueCode) ?? valueCode
  }
  try {
    const parsed: unknown = JSON.parse(enumOptionsJson)
    if (Array.isArray(parsed)) {
      for (const item of parsed) {
        if (
          typeof item === 'object' &&
          item !== null &&
          'code' in item &&
          'label' in item &&
          String((item as { code: unknown }).code) === valueCode
        ) {
          return String((item as { label: unknown }).label)
        }
      }
    }
  } catch {
    return getClinicalEnumValueLabel(valueCode) ?? valueCode
  }
  return getClinicalEnumValueLabel(valueCode) ?? valueCode
}

export function getDefaultValidUntilIsoDate(purposeType: string): string {
  if (purposeType !== 'STUDY_OR_WORK' && purposeType !== 'PERIODIC') {
    return ''
  }
  const nextYear = new Date()
  nextYear.setFullYear(nextYear.getFullYear() + 1)
  const yyyy = nextYear.getFullYear()
  const mm = String(nextYear.getMonth() + 1).padStart(2, '0')
  const dd = String(nextYear.getDate()).padStart(2, '0')
  return `${yyyy}-${mm}-${dd}`
}

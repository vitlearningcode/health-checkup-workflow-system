import { z } from 'zod'
import {
  DIAGNOSTIC_CATEGORIES,
  DIAGNOSTIC_RESULT_DATA_TYPES,
} from '../../shared/constants/domain'

const optionalDecimalString = z
  .string()
  .trim()
  .refine((val) => val === '' || !Number.isNaN(Number(val)), {
    message: 'Giá trị ngưỡng tham chiếu phải là số hợp lệ.',
  })

export function parseOptionalNumber(raw: string): number | null {
  const trimmed = raw.trim()
  if (trimmed === '') {
    return null
  }
  const parsed = Number(trimmed)
  return Number.isFinite(parsed) ? parsed : null
}

export const upsertDiagnosticServiceSchema = z
  .object({
    serviceCode: z
      .string()
      .trim()
      .min(1, 'Mã dịch vụ cận lâm sàng không được để trống.')
      .max(40, 'Mã dịch vụ cận lâm sàng tối đa 40 ký tự.'),
    serviceName: z
      .string()
      .trim()
      .min(1, 'Tên dịch vụ cận lâm sàng không được để trống.')
      .max(200, 'Tên dịch vụ cận lâm sàng tối đa 200 ký tự.'),
    category: z.enum(DIAGNOSTIC_CATEGORIES, {
      error: 'Vui lòng chọn nhóm cận lâm sàng.',
    }),
    resultDataType: z.enum(DIAGNOSTIC_RESULT_DATA_TYPES, {
      error: 'Vui lòng chọn kiểu dữ liệu kết quả.',
    }),
    unit: z.string().trim().max(30, 'Đơn vị đo tối đa 30 ký tự.'),
    refMinMale: optionalDecimalString,
    refMaxMale: optionalDecimalString,
    refMinFemale: optionalDecimalString,
    refMaxFemale: optionalDecimalString,
    refTextNormal: z
      .string()
      .trim()
      .max(120, 'Mô tả khoảng tham chiếu bình thường tối đa 120 ký tự.'),
    defaultPrice: z
      .number({ error: 'Vui lòng nhập đơn giá hợp lệ.' })
      .min(0, 'Đơn giá mặc định không được âm.'),
    isActive: z.boolean(),
  })
  .superRefine((data, ctx) => {
    const minM = parseOptionalNumber(data.refMinMale)
    const maxM = parseOptionalNumber(data.refMaxMale)
    if (minM !== null && maxM !== null && maxM < minM) {
      ctx.addIssue({
        code: 'custom',
        path: ['refMaxMale'],
        message: 'Ngưỡng tối đa (Nam) phải lớn hơn hoặc bằng ngưỡng tối thiểu (Nam).',
      })
    }

    const minF = parseOptionalNumber(data.refMinFemale)
    const maxF = parseOptionalNumber(data.refMaxFemale)
    if (minF !== null && maxF !== null && maxF < minF) {
      ctx.addIssue({
        code: 'custom',
        path: ['refMaxFemale'],
        message: 'Ngưỡng tối đa (Nữ) phải lớn hơn hoặc bằng ngưỡng tối thiểu (Nữ).',
      })
    }
  })

export type UpsertDiagnosticServiceFormValues = z.infer<
  typeof upsertDiagnosticServiceSchema
>

export const updateDiagnosticServicePriceSchema = z.object({
  defaultPrice: z
    .number({ error: 'Vui lòng nhập đơn giá hợp lệ.' })
    .min(0, 'Đơn giá mặc định không được âm.'),
})

export type UpdateDiagnosticServicePriceFormValues = z.infer<
  typeof updateDiagnosticServicePriceSchema
>

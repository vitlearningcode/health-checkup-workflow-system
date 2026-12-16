import { z } from 'zod'
import {
  APPLICABLE_GENDERS,
  CLINICAL_PARAMETER_DATA_TYPES,
  CONCLUSION_MODES,
  EXAM_PURPOSE_TYPES,
  SERVICE_PACKAGE_ITEM_TYPES,
} from '../../shared/constants/domain'
import type { EnumOptionItem } from './types'

const isoDateRegex = /^\d{4}-\d{2}-\d{2}$/

const optionalNumStr = z
  .string()
  .trim()
  .refine((val) => val === '' || !Number.isNaN(Number(val)), {
    message: 'Giá trị phải là số hợp lệ.',
  })

const optionalPositiveIntStr = z
  .string()
  .trim()
  .refine(
    (val) => {
      if (val === '') {
        return true
      }
      const n = Number(val)
      return Number.isInteger(n) && n > 0 && n <= 32767
    },
    { message: 'Giá trị phải là số nguyên dương hợp lệ.' },
  )

export function toNullableNumber(raw: string): number | null {
  const trimmed = raw.trim()
  if (trimmed === '') {
    return null
  }
  const parsed = Number(trimmed)
  return Number.isFinite(parsed) ? parsed : null
}

export function parseEnumOptionsJson(raw: string | null | undefined): EnumOptionItem[] {
  if (!raw || raw.trim() === '') {
    return []
  }
  try {
    const parsed: unknown = JSON.parse(raw)
    if (!Array.isArray(parsed)) {
      return []
    }
    const items: EnumOptionItem[] = []
    for (const entry of parsed) {
      if (typeof entry === 'string' && entry.trim() !== '') {
        items.push({ code: entry.trim(), label: entry.trim() })
      } else if (typeof entry === 'object' && entry !== null) {
        const record = entry as Record<string, unknown>
        const code = typeof record.code === 'string' ? record.code.trim() : ''
        const label =
          typeof record.label === 'string' && record.label.trim() !== ''
            ? record.label.trim()
            : code
        if (code !== '') {
          items.push({ code, label })
        }
      }
    }
    return items
  } catch {
    return []
  }
}

export function serializeEnumOptionsJson(options: readonly EnumOptionItem[]): string {
  const cleaned = options
    .map((o) => ({
      code: o.code.trim(),
      label: o.label.trim() || o.code.trim(),
    }))
    .filter((o) => o.code !== '')
  return JSON.stringify(cleaned)
}

export const createTemplateSchema = z
  .object({
    formCode: z
      .string()
      .trim()
      .min(1, 'Mã biểu mẫu không được để trống.')
      .max(50, 'Mã biểu mẫu tối đa 50 ký tự.'),
    versionNo: optionalPositiveIntStr,
    title: z
      .string()
      .trim()
      .min(1, 'Tiêu đề biểu mẫu không được để trống.')
      .max(200, 'Tiêu đề biểu mẫu tối đa 200 ký tự.'),
    legalBasis: z
      .string()
      .trim()
      .min(1, 'Căn cứ pháp lý không được để trống.')
      .max(150, 'Căn cứ pháp lý tối đa 150 ký tự.'),
    minAgeYears: z
      .number({ error: 'Vui lòng nhập độ tuổi tối thiểu hợp lệ.' })
      .int('Độ tuổi phải là số nguyên.')
      .min(0, 'Độ tuổi tối thiểu không được âm.')
      .max(150, 'Độ tuổi tối thiểu không vượt quá 150.'),
    maxAgeYears: z
      .string()
      .trim()
      .refine(
        (val) => {
          if (val === '') {
            return true
          }
          const n = Number(val)
          return Number.isInteger(n) && n >= 0 && n <= 150
        },
        { message: 'Độ tuổi tối đa phải là số nguyên từ 0 đến 150.' },
      ),
    conclusionMode: z.enum(CONCLUSION_MODES, {
      error: 'Vui lòng chọn chế độ kết luận.',
    }),
    effectiveFrom: z
      .string()
      .trim()
      .regex(isoDateRegex, 'Vui lòng chọn ngày bắt đầu hiệu lực.'),
    effectiveTo: z
      .string()
      .trim()
      .refine((val) => val === '' || isoDateRegex.test(val), {
        message: 'Ngày kết thúc không hợp lệ.',
      }),
  })
  .superRefine((data, ctx) => {
    const maxAge = toNullableNumber(data.maxAgeYears)
    if (maxAge !== null && maxAge < data.minAgeYears) {
      ctx.addIssue({
        code: 'custom',
        path: ['maxAgeYears'],
        message: 'Độ tuổi tối đa phải lớn hơn hoặc bằng độ tuổi tối thiểu.',
      })
    }

    if (data.effectiveTo !== '' && data.effectiveTo < data.effectiveFrom) {
      ctx.addIssue({
        code: 'custom',
        path: ['effectiveTo'],
        message: 'Ngày kết thúc hiệu lực phải lớn hơn hoặc bằng ngày bắt đầu.',
      })
    }
  })

export type CreateTemplateFormValues = z.infer<typeof createTemplateSchema>

export const enumOptionItemSchema = z.object({
  code: z.string().trim().min(1, 'Mã lựa chọn không được để trống.'),
  label: z.string().trim().min(1, 'Nhãn hiển thị không được để trống.'),
})

export const clinicalParameterSchema = z
  .object({
    specialtyId: z.string().trim().min(1, 'Vui lòng chọn chuyên khoa lá.'),
    paramCode: z
      .string()
      .trim()
      .min(1, 'Mã tham số không được để trống.')
      .max(64, 'Mã tham số tối đa 64 ký tự.'),
    paramName: z
      .string()
      .trim()
      .min(1, 'Tên tham số không được để trống.')
      .max(150, 'Tên tham số tối đa 150 ký tự.'),
    subGroup: z.string().trim().max(100, 'Nhóm con tham số tối đa 100 ký tự.'),
    dataType: z.enum(CLINICAL_PARAMETER_DATA_TYPES, {
      error: 'Vui lòng chọn kiểu dữ liệu tham số.',
    }),
    unit: z.string().trim().max(30, 'Đơn vị đo tối đa 30 ký tự.'),
    enumOptions: z.array(enumOptionItemSchema),
    validMin: optionalNumStr,
    validMax: optionalNumStr,
    normalMinMale: optionalNumStr,
    normalMaxMale: optionalNumStr,
    normalMinFemale: optionalNumStr,
    normalMaxFemale: optionalNumStr,
    isRequired: z.boolean(),
    applicableGender: z.enum(APPLICABLE_GENDERS),
    displayOrder: z
      .number({ error: 'Vui lòng nhập thứ tự hiển thị hợp lệ.' })
      .int('Thứ tự hiển thị phải là số nguyên.')
      .min(1, 'Thứ tự hiển thị phải lớn hơn 0.')
      .max(32767, 'Thứ tự hiển thị tối đa 32767.'),
  })
  .superRefine((data, ctx) => {
    if (data.dataType === 'ENUM') {
      const validItems = data.enumOptions.filter(
        (item) => item.code.trim() !== '' && item.label.trim() !== '',
      )
      if (validItems.length === 0) {
        ctx.addIssue({
          code: 'custom',
          path: ['enumOptions'],
          message: 'Tham số kiểu ENUM phải có ít nhất 1 lựa chọn (Mã & Nhãn hiển thị).',
        })
      }
      const seenCodes = new Set<string>()
      for (const item of validItems) {
        const key = item.code.trim().toUpperCase()
        if (seenCodes.has(key)) {
          ctx.addIssue({
            code: 'custom',
            path: ['enumOptions'],
            message: `Mã lựa chọn "${item.code}" bị trùng lặp.`,
          })
          break
        }
        seenCodes.add(key)
      }
    }

    if (data.dataType === 'NUMERIC') {
      const vMin = toNullableNumber(data.validMin)
      const vMax = toNullableNumber(data.validMax)
      const nMinM = toNullableNumber(data.normalMinMale)
      const nMaxM = toNullableNumber(data.normalMaxMale)
      const nMinF = toNullableNumber(data.normalMinFemale)
      const nMaxF = toNullableNumber(data.normalMaxFemale)

      if (vMin !== null && vMax !== null && vMax < vMin) {
        ctx.addIssue({
          code: 'custom',
          path: ['validMax'],
          message: 'Ngưỡng hợp lệ tối đa phải ≥ ngưỡng hợp lệ tối thiểu.',
        })
      }
      if (nMinM !== null && nMaxM !== null && nMaxM < nMinM) {
        ctx.addIssue({
          code: 'custom',
          path: ['normalMaxMale'],
          message: 'Ngưỡng bình thường tối đa (Nam) phải ≥ tối thiểu (Nam).',
        })
      }
      if (nMinF !== null && nMaxF !== null && nMaxF < nMinF) {
        ctx.addIssue({
          code: 'custom',
          path: ['normalMaxFemale'],
          message: 'Ngưỡng bình thường tối đa (Nữ) phải ≥ tối thiểu (Nữ).',
        })
      }

      const normalValues = [nMinM, nMaxM, nMinF, nMaxF].filter(
        (val): val is number => val !== null,
      )
      if (vMin !== null && normalValues.some((val) => val < vMin)) {
        ctx.addIssue({
          code: 'custom',
          path: ['validMin'],
          message:
            'Khoảng giá trị bình thường không được nhỏ hơn ngưỡng hợp lệ tối thiểu (validMin).',
        })
      }
      if (vMax !== null && normalValues.some((val) => val > vMax)) {
        ctx.addIssue({
          code: 'custom',
          path: ['validMax'],
          message:
            'Khoảng giá trị bình thường không được vượt quá ngưỡng hợp lệ tối đa (validMax).',
        })
      }
    }
  })

export type ClinicalParameterFormValues = z.infer<typeof clinicalParameterSchema>

export const upsertServicePackageSchema = z.object({
  packageCode: z
    .string()
    .trim()
    .min(1, 'Mã gói khám không được để trống.')
    .max(40, 'Mã gói khám tối đa 40 ký tự.'),
  packageName: z
    .string()
    .trim()
    .min(1, 'Tên gói khám không được để trống.')
    .max(200, 'Tên gói khám tối đa 200 ký tự.'),
  templateVersionId: z
    .string()
    .trim()
    .min(1, 'Vui lòng chọn phiên bản biểu mẫu áp dụng.'),
  purposeType: z.enum(EXAM_PURPOSE_TYPES, {
    error: 'Vui lòng chọn mục đích khám.',
  }),
  applicableGender: z.enum(APPLICABLE_GENDERS),
  basePrice: z
    .number({ error: 'Vui lòng nhập giá gói hợp lệ.' })
    .min(0, 'Giá gói khám không được âm.'),
  isActive: z.boolean(),
})

export type UpsertServicePackageFormValues = z.infer<typeof upsertServicePackageSchema>

export const addServicePackageItemSchema = z
  .object({
    itemType: z.enum(SERVICE_PACKAGE_ITEM_TYPES),
    targetId: z.string().trim().min(1, 'Vui lòng chọn hạng mục cần thêm vào gói khám.'),
    isRequired: z.boolean(),
    allowExemption: z.boolean(),
    applicableGender: z.enum(APPLICABLE_GENDERS),
    itemPriceSnapshot: optionalNumStr,
  })
  .superRefine((data, ctx) => {
    const snap = toNullableNumber(data.itemPriceSnapshot)
    if (snap !== null && snap < 0) {
      ctx.addIssue({
        code: 'custom',
        path: ['itemPriceSnapshot'],
        message: 'Đơn giá chụp trong gói khám không được âm.',
      })
    }
  })

export type AddServicePackageItemFormValues = z.infer<
  typeof addServicePackageItemSchema
>

export function computeSavingsInfo(basePrice: number, totalRetailPrice: number) {
  const diff = totalRetailPrice - basePrice
  const percent =
    totalRetailPrice > 0 ? Math.round((diff / totalRetailPrice) * 100) : 0
  return { diff, percent }
}

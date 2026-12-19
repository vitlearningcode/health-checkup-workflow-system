import { z } from 'zod'
import {
  BLOOD_TYPES,
  CITIZEN_ID_TYPES,
  PATIENT_GENDERS,
} from '../../shared/constants/domain'
import { getTodayIsoDate } from '../../shared/utils/format'

const vn12DigitRegex = /^\d{12}$/
const isoCountryRegex = /^[A-Z]{2}$/
const isoDateRegex = /^\d{4}-\d{2}-\d{2}$/
const bloodTypeSet = new Set<string>(BLOOD_TYPES)

export const upsertPatientSchema = z
  .object({
    citizenIdType: z.enum(CITIZEN_ID_TYPES, {
      error: 'Vui lòng chọn loại giấy tờ tùy thân.',
    }),
    nationalityCode: z
      .string()
      .trim()
      .transform((v) => v.toUpperCase())
      .refine((v) => isoCountryRegex.test(v), {
        message: 'Mã quốc tịch phải gồm đúng 2 ký tự chữ cái (ví dụ: VN).',
      }),
    citizenId: z
      .string()
      .trim()
      .min(1, 'Số giấy tờ tùy thân không được để trống.')
      .max(20, 'Số giấy tờ tùy thân không vượt quá 20 ký tự.'),
    citizenIdIssuedDate: z
      .string()
      .trim()
      .refine((val) => val === '' || isoDateRegex.test(val), {
        message: 'Ngày cấp giấy tờ không hợp lệ.',
      }),
    citizenIdIssuedPlace: z
      .string()
      .trim()
      .max(150, 'Nơi cấp giấy tờ tối đa 150 ký tự.'),
    fullName: z
      .string()
      .trim()
      .min(1, 'Họ và tên không được để trống.')
      .max(150, 'Họ và tên không vượt quá 150 ký tự.'),
    dateOfBirth: z
      .string()
      .trim()
      .regex(isoDateRegex, 'Vui lòng chọn ngày sinh hợp lệ.'),
    gender: z.enum(PATIENT_GENDERS, {
      error: 'Vui lòng chọn giới tính.',
    }),
    ethnicity: z.string().trim().max(50, 'Dân tộc tối đa 50 ký tự.'),
    bloodType: z
      .string()
      .trim()
      .refine((val) => val === '' || bloodTypeSet.has(val.toUpperCase()), {
        message: 'Nhóm máu không hợp lệ (ví dụ: A+, O+, AB-...).',
      }),
    phoneNumber: z
      .string()
      .trim()
      .max(20, 'Số điện thoại không vượt quá 20 ký tự.'),
    currentProvince: z
      .string()
      .trim()
      .min(1, 'Tỉnh/Thành phố nơi ở hiện tại không được để trống.')
      .max(100, 'Tên Tỉnh/Thành phố không vượt quá 100 ký tự.'),
    currentWard: z
      .string()
      .trim()
      .min(1, 'Xã/Phường nơi ở hiện tại không được để trống.')
      .max(100, 'Tên Xã/Phường không vượt quá 100 ký tự.'),
    currentStreetAddress: z
      .string()
      .trim()
      .max(255, 'Địa chỉ chi tiết không vượt quá 255 ký tự.'),
    occupation: z.string().trim().max(150, 'Nghề nghiệp tối đa 150 ký tự.'),
    workplaceName: z.string().trim().max(200, 'Nơi làm việc / học tập tối đa 200 ký tự.'),
  })
  .superRefine((data, ctx) => {
    if (data.citizenIdType === 'CCCD' || data.citizenIdType === 'PERSONAL_ID') {
      if (data.nationalityCode !== 'VN' || !vn12DigitRegex.test(data.citizenId)) {
        ctx.addIssue({
          code: 'custom',
          path: ['citizenId'],
          message: 'CCCD / Số định danh cá nhân Việt Nam phải gồm đúng 12 chữ số.',
        })
      }
    }

    const today = getTodayIsoDate()
    if (data.dateOfBirth < '1900-01-01') {
      ctx.addIssue({
        code: 'custom',
        path: ['dateOfBirth'],
        message: 'Ngày sinh không hợp lệ (từ năm 1900 trở đi).',
      })
    }
    if (data.dateOfBirth > today) {
      ctx.addIssue({
        code: 'custom',
        path: ['dateOfBirth'],
        message: 'Ngày sinh không được vượt quá ngày hiện tại.',
      })
    }

    if (data.citizenIdIssuedDate !== '' && data.citizenIdIssuedDate < data.dateOfBirth) {
      ctx.addIssue({
        code: 'custom',
        path: ['citizenIdIssuedDate'],
        message: 'Ngày cấp giấy tờ tùy thân phải lớn hơn hoặc bằng ngày sinh.',
      })
    }
  })

export type UpsertPatientFormValues = z.infer<typeof upsertPatientSchema>

export const cancelExamCaseSchema = z.object({
  cancelReason: z
    .string()
    .trim()
    .min(5, 'Lý do hủy hồ sơ phải có tối thiểu 5 ký tự.')
    .max(500, 'Lý do hủy hồ sơ tối đa 500 ký tự.'),
})

export type CancelExamCaseFormValues = z.infer<typeof cancelExamCaseSchema>

export function calculateAgeFromIsoDate(dobIso: string | null | undefined): number | null {
  if (!dobIso || !isoDateRegex.test(dobIso.trim())) {
    return null
  }
  const [y, m, d] = dobIso.trim().split('-').map(Number)
  const today = new Date()
  let age = today.getFullYear() - y
  const currentMonth = today.getMonth() + 1
  if (currentMonth < m || (currentMonth === m && today.getDate() < d)) {
    age -= 1
  }
  return age >= 0 ? age : null
}

export function formatFullAddress(
  street?: string | null,
  ward?: string | null,
  province?: string | null,
): string {
  const parts = [street, ward, province]
    .map((p) => p?.trim() ?? '')
    .filter((p) => p.length > 0)
  return parts.length > 0 ? parts.join(', ') : '—'
}

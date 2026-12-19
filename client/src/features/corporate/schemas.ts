import { z } from 'zod'
import { CORPORATE_CONTRACT_STATUSES } from '../../shared/constants/domain'
import type { BatchRowRawPayload, BatchRowValidationErrorDto } from './types'

const isoDateRegex = /^\d{4}-\d{2}-\d{2}$/

export const upsertCorporateContractSchema = z
  .object({
    contractCode: z
      .string()
      .trim()
      .min(1, 'Mã hợp đồng không được để trống.')
      .max(40, 'Mã hợp đồng không vượt quá 40 ký tự.'),
    companyName: z
      .string()
      .trim()
      .min(1, 'Tên doanh nghiệp không được để trống.')
      .max(250, 'Tên doanh nghiệp không vượt quá 250 ký tự.'),
    taxCode: z
      .string()
      .trim()
      .min(1, 'Mã số thuế không được để trống.')
      .max(20, 'Mã số thuế không vượt quá 20 ký tự.'),
    contactPerson: z
      .string()
      .trim()
      .min(1, 'Người liên hệ không được để trống.')
      .max(150, 'Người liên hệ tối đa 150 ký tự.'),
    contactPhone: z
      .string()
      .trim()
      .min(1, 'Số điện thoại liên hệ không được để trống.')
      .max(20, 'Số điện thoại tối đa 20 ký tự.'),
    defaultPackageMaleId: z
      .string()
      .trim()
      .min(1, 'Vui lòng chọn gói khám mặc định cho nhân sự Nam.'),
    defaultPackageFemaleId: z
      .string()
      .trim()
      .min(1, 'Vui lòng chọn gói khám mặc định cho nhân sự Nữ.'),
    expectedHeadcount: z
      .number({ error: 'Vui lòng nhập số lượng nhân sự dự kiến hợp lệ.' })
      .int('Số lượng nhân sự phải là số nguyên.')
      .min(1, 'Số lượng nhân sự dự kiến phải lớn hơn 0.'),
    startDate: z
      .string()
      .trim()
      .regex(isoDateRegex, 'Vui lòng chọn ngày bắt đầu hợp đồng.'),
    endDate: z
      .string()
      .trim()
      .regex(isoDateRegex, 'Vui lòng chọn ngày kết thúc hợp đồng.'),
    status: z.enum(CORPORATE_CONTRACT_STATUSES, {
      error: 'Vui lòng chọn trạng thái hợp đồng.',
    }),
  })
  .superRefine((data, ctx) => {
    if (data.endDate < data.startDate) {
      ctx.addIssue({
        code: 'custom',
        path: ['endDate'],
        message: 'Ngày kết thúc hợp đồng phải lớn hơn hoặc bằng ngày bắt đầu.',
      })
    }
  })

export type UpsertCorporateContractFormValues = z.infer<typeof upsertCorporateContractSchema>

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null
}

function readStringOrNull(record: Record<string, unknown>, key: string): string | null {
  const val = record[key]
  if (typeof val === 'string') {
    const trimmed = val.trim()
    return trimmed.length > 0 ? trimmed : null
  }
  return null
}

export function parseBatchRowRawPayload(rawJson: string | null | undefined): BatchRowRawPayload {
  const empty: BatchRowRawPayload = {
    citizenId: null,
    fullName: null,
    dob: null,
    dateOfBirthRaw: null,
    gender: null,
    genderRaw: null,
    phoneNumber: null,
    currentProvince: null,
    currentWard: null,
    currentStreetAddress: null,
    occupation: null,
  }

  if (!rawJson || rawJson.trim().length === 0) {
    return empty
  }

  try {
    const parsed: unknown = JSON.parse(rawJson)
    if (!isRecord(parsed)) {
      return empty
    }
    return {
      citizenId: readStringOrNull(parsed, 'citizenId'),
      fullName: readStringOrNull(parsed, 'fullName'),
      dob: readStringOrNull(parsed, 'dob'),
      dateOfBirthRaw: readStringOrNull(parsed, 'dateOfBirthRaw'),
      gender: readStringOrNull(parsed, 'gender'),
      genderRaw: readStringOrNull(parsed, 'genderRaw'),
      phoneNumber: readStringOrNull(parsed, 'phoneNumber'),
      currentProvince: readStringOrNull(parsed, 'currentProvince'),
      currentWard: readStringOrNull(parsed, 'currentWard'),
      currentStreetAddress: readStringOrNull(parsed, 'currentStreetAddress'),
      occupation: readStringOrNull(parsed, 'occupation'),
    }
  } catch {
    return empty
  }
}

export function parseBatchRowValidationErrors(
  rawJson: string | null | undefined,
): BatchRowValidationErrorDto[] {
  if (!rawJson || rawJson.trim().length === 0) {
    return []
  }

  try {
    const parsed: unknown = JSON.parse(rawJson)
    if (!Array.isArray(parsed)) {
      return []
    }
    const list: BatchRowValidationErrorDto[] = []
    for (const item of parsed) {
      if (isRecord(item) && typeof item.message === 'string' && item.message.trim().length > 0) {
        list.push({
          field: typeof item.field === 'string' ? item.field : 'general',
          message: item.message.trim(),
        })
      }
    }
    return list
  } catch {
    return []
  }
}

export function getBatchSessionStorageKey(contractId: string): string {
  return `ksk_last_batch_${contractId}`
}

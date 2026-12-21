import { z } from 'zod'
import type { ClinicalAbnormalFlag, PatientGender } from '../../shared/constants/domain'
import { parseEnumOptionsJson } from '../catalog/schemas'
import type {
  ClinicalParameterObservationDto,
  ClinicalStationDetailDto,
  ParameterDraftValue,
  ParameterObservationInput,
  StationDraftState,
} from './types'

export const exemptStationSchema = z.object({
  exemptionReason: z
    .string()
    .trim()
    .min(5, 'Lý do miễn khám phải có tối thiểu 5 ký tự.')
    .max(500, 'Lý do miễn khám tối đa 500 ký tự.'),
})
export type ExemptStationFormValues = z.infer<typeof exemptStationSchema>

export const reopenStationSchema = z.object({
  reason: z
    .string()
    .trim()
    .min(5, 'Lý do mở lại trạm khám phải có tối thiểu 5 ký tự.')
    .max(500, 'Lý do mở lại trạm khám tối đa 500 ký tự.'),
})
export type ReopenStationFormValues = z.infer<typeof reopenStationSchema>

export const supplementalOrderSchema = z.object({
  targetId: z.string().trim().min(1, 'Vui lòng chọn chuyên khoa hoặc dịch vụ CLS cần chỉ định.'),
  isRequired: z.boolean(),
  reason: z.string().trim().max(500, 'Lý do chỉ định tối đa 500 ký tự.'),
})
export type SupplementalOrderFormValues = z.infer<typeof supplementalOrderSchema>

function normalizeFlag(raw: string | null | undefined): ClinicalAbnormalFlag {
  if (raw === 'LOW' || raw === 'HIGH' || raw === 'ABNORMAL' || raw === 'CRITICAL') {
    return raw
  }
  return 'NORMAL'
}

export function createInitialParameterDraft(
  param: ClinicalParameterObservationDto,
): ParameterDraftValue {
  return {
    numericText:
      param.valueNumeric !== null && param.valueNumeric !== undefined
        ? String(param.valueNumeric)
        : '',
    textValue: param.valueText ?? '',
    boolValue: param.valueBool,
    codeValue: param.valueCode ?? '',
    abnormalFlag: normalizeFlag(param.abnormalFlag),
    note: param.note ?? '',
  }
}

export function createInitialStationDraft(detail: ClinicalStationDetailDto): StationDraftState {
  const observations: Record<string, ParameterDraftValue> = {}
  for (const param of detail.parameters) {
    observations[param.parameterDefId] = createInitialParameterDraft(param)
  }

  return {
    observations,
    specialtyConclusion: detail.specialtyConclusion ?? '',
    specialtyClassification: detail.specialtyClassification,
    reason: '',
  }
}

export function getGenderNormalBounds(
  param: ClinicalParameterObservationDto,
  gender: PatientGender,
): { normalMin: number | null; normalMax: number | null } {
  if (gender === 'FEMALE') {
    return {
      normalMin: param.normalMinFemale ?? param.normalMinMale,
      normalMax: param.normalMaxFemale ?? param.normalMaxMale,
    }
  }
  return {
    normalMin: param.normalMinMale,
    normalMax: param.normalMaxMale,
  }
}

export function formatNormalRangeLabel(
  param: ClinicalParameterObservationDto,
  gender: PatientGender,
): string | null {
  const { normalMin, normalMax } = getGenderNormalBounds(param, gender)
  if (normalMin === null && normalMax === null) {
    return null
  }
  const unitPart = param.unit ? ` ${param.unit}` : ''
  if (normalMin !== null && normalMax !== null) {
    return `${normalMin}–${normalMax}${unitPart}`
  }
  if (normalMin !== null) {
    return `≥ ${normalMin}${unitPart}`
  }
  return `≤ ${normalMax}${unitPart}`
}

export interface EvaluatedParameterState {
  isEmpty: boolean
  abnormalFlag: ClinicalAbnormalFlag
  validationError: string | null
}

function parseNumericInput(raw: string): number | null {
  const trimmed = raw.trim()
  if (trimmed === '') {
    return null
  }
  const parsed = Number(trimmed.replace(',', '.'))
  return Number.isFinite(parsed) ? parsed : Number.NaN
}

export function evaluateParameterState(
  param: ClinicalParameterObservationDto,
  draft: ParameterDraftValue,
  gender: PatientGender,
): EvaluatedParameterState {
  switch (param.dataType) {
    case 'NUMERIC': {
      const parsed = parseNumericInput(draft.numericText)
      if (parsed === null) {
        return { isEmpty: true, abnormalFlag: 'NORMAL', validationError: null }
      }
      if (Number.isNaN(parsed)) {
        return {
          isEmpty: false,
          abnormalFlag: 'NORMAL',
          validationError: `Giá trị của "${param.paramName}" phải là số hợp lệ.`,
        }
      }
      if (param.validMin !== null && parsed < param.validMin) {
        return {
          isEmpty: false,
          abnormalFlag: 'LOW',
          validationError: `Giá trị nhỏ hơn ngưỡng hợp lệ tối thiểu (${param.validMin}).`,
        }
      }
      if (param.validMax !== null && parsed > param.validMax) {
        return {
          isEmpty: false,
          abnormalFlag: 'HIGH',
          validationError: `Giá trị vượt quá ngưỡng hợp lệ tối đa (${param.validMax}).`,
        }
      }

      const { normalMin, normalMax } = getGenderNormalBounds(param, gender)
      let flag: ClinicalAbnormalFlag = 'NORMAL'
      if (normalMin !== null && parsed < normalMin) {
        flag = 'LOW'
      } else if (normalMax !== null && parsed > normalMax) {
        flag = 'HIGH'
      }
      if (draft.abnormalFlag === 'CRITICAL') {
        flag = 'CRITICAL'
      }
      return { isEmpty: false, abnormalFlag: flag, validationError: null }
    }

    case 'TEXT': {
      const isEmpty = draft.textValue.trim().length === 0
      return {
        isEmpty,
        abnormalFlag: isEmpty ? 'NORMAL' : draft.abnormalFlag,
        validationError: null,
      }
    }

    case 'BOOLEAN': {
      const isEmpty = draft.boolValue === null
      return {
        isEmpty,
        abnormalFlag: isEmpty ? 'NORMAL' : draft.abnormalFlag,
        validationError: null,
      }
    }

    case 'ENUM': {
      const code = draft.codeValue.trim()
      if (code === '') {
        return { isEmpty: true, abnormalFlag: 'NORMAL', validationError: null }
      }
      const options = parseEnumOptionsJson(param.enumOptionsJson)
      const allowedCodes = options.map((o) => o.code)
      const upper = code.toUpperCase()
      let flag: ClinicalAbnormalFlag = 'NORMAL'
      if (upper === 'NORMAL' || upper === '10/10') {
        flag = 'NORMAL'
      } else if (allowedCodes.some((c) => c.toUpperCase() === 'NORMAL')) {
        flag = 'ABNORMAL'
      } else if (draft.abnormalFlag !== 'NORMAL') {
        flag = draft.abnormalFlag
      }
      return { isEmpty: false, abnormalFlag: flag, validationError: null }
    }
  }
}

export function buildObservationInput(
  param: ClinicalParameterObservationDto,
  draft: ParameterDraftValue,
  gender: PatientGender,
): ParameterObservationInput {
  const note = draft.note.trim() === '' ? null : draft.note.trim()
  const evaluated = evaluateParameterState(param, draft, gender)

  // Strict type exclusivity matching Backend ParameterDataTypeValidators.cs
  switch (param.dataType) {
    case 'NUMERIC': {
      const parsed = parseNumericInput(draft.numericText)
      const validNum = parsed !== null && Number.isFinite(parsed) ? parsed : null
      return {
        parameterDefId: param.parameterDefId,
        valueNumeric: validNum,
        valueText: null,
        valueBool: null,
        valueCode: null,
        abnormalFlag: validNum !== null ? evaluated.abnormalFlag : null,
        note,
      }
    }
    case 'TEXT': {
      const text = draft.textValue.trim() === '' ? null : draft.textValue.trim()
      return {
        parameterDefId: param.parameterDefId,
        valueNumeric: null,
        valueText: text,
        valueBool: null,
        valueCode: null,
        abnormalFlag: text !== null ? evaluated.abnormalFlag : null,
        note,
      }
    }
    case 'BOOLEAN': {
      return {
        parameterDefId: param.parameterDefId,
        valueNumeric: null,
        valueText: null,
        valueBool: draft.boolValue,
        valueCode: null,
        abnormalFlag: draft.boolValue !== null ? evaluated.abnormalFlag : null,
        note,
      }
    }
    case 'ENUM': {
      const code = draft.codeValue.trim() === '' ? null : draft.codeValue.trim()
      return {
        parameterDefId: param.parameterDefId,
        valueNumeric: null,
        valueText: null,
        valueBool: null,
        valueCode: code,
        abnormalFlag: code !== null ? evaluated.abnormalFlag : null,
        note,
      }
    }
  }
}

export function validateStationDraftBeforeSubmit(
  detail: ClinicalStationDetailDto,
  draft: StationDraftState,
  targetStatus: 'IN_PROGRESS' | 'COMPLETED',
): string | null {
  for (const param of detail.parameters) {
    const pDraft = draft.observations[param.parameterDefId] ?? createInitialParameterDraft(param)
    const state = evaluateParameterState(param, pDraft, detail.gender)
    if (state.validationError) {
      return `${param.paramName}: ${state.validationError}`
    }
    if (targetStatus === 'COMPLETED' && param.isRequired && state.isEmpty) {
      return `Tham số bắt buộc "${param.paramName}" chưa được nhập giá trị.`
    }
  }

  if (targetStatus === 'COMPLETED') {
    if (draft.specialtyConclusion.trim().length === 0) {
      return 'Bắt buộc nhập kết luận chuyên khoa trước khi hoàn tất trạm khám.'
    }
    if (detail.purposeType !== 'ON_DEMAND' && !draft.specialtyClassification) {
      return 'Bắt buộc chọn phân loại sức khỏe chuyên khoa (Loại I – V) trước khi hoàn tất.'
    }
  }

  return null
}

export function applyNormalDefaultsToDraft(
  detail: ClinicalStationDetailDto,
  current: StationDraftState,
): StationDraftState {
  const nextObs: Record<string, ParameterDraftValue> = { ...current.observations }
  for (const param of detail.parameters) {
    const existing = nextObs[param.parameterDefId] ?? createInitialParameterDraft(param)
    if (param.dataType === 'ENUM') {
      const options = parseEnumOptionsJson(param.enumOptionsJson)
      const normalOpt = options.find((o) => o.code.toUpperCase() === 'NORMAL')
      const tenOpt = options.find((o) => o.code === '10/10')
      const pick = normalOpt ?? tenOpt
      if (pick && existing.codeValue.trim() === '') {
        nextObs[param.parameterDefId] = {
          ...existing,
          codeValue: pick.code,
          abnormalFlag: 'NORMAL',
        }
      }
    } else if (param.dataType === 'TEXT' && existing.textValue.trim() === '') {
      nextObs[param.parameterDefId] = {
        ...existing,
        textValue: 'Bình thường, chưa phát hiện bất thường lâm sàng',
        abnormalFlag: 'NORMAL',
      }
    } else if (param.dataType === 'BOOLEAN' && existing.boolValue === null) {
      nextObs[param.parameterDefId] = {
        ...existing,
        boolValue: false,
        abnormalFlag: 'NORMAL',
      }
    } else if (param.dataType === 'NUMERIC' && existing.numericText.trim() === '') {
      const { normalMin, normalMax } = getGenderNormalBounds(param, detail.gender)
      if (normalMin !== null && normalMax !== null) {
        const mid = Math.round(((normalMin + normalMax) / 2) * 10) / 10
        nextObs[param.parameterDefId] = {
          ...existing,
          numericText: String(mid),
          abnormalFlag: 'NORMAL',
        }
      }
    }
  }

  return {
    ...current,
    observations: nextObs,
    specialtyConclusion:
      current.specialtyConclusion.trim() === '' ? 'Bình thường' : current.specialtyConclusion,
    specialtyClassification:
      detail.purposeType === 'ON_DEMAND' ? null : (current.specialtyClassification ?? 1),
  }
}

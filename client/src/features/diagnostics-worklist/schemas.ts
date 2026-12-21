import { z } from 'zod'
import type { ClinicalAbnormalFlag, PatientGender } from '../../shared/constants/domain'
import type { DiagnosticOrderDetailDto, PanelJsonMetricRow } from './types'

export const cancelDiagnosticOrderSchema = z.object({
  cancelReason: z
    .string()
    .trim()
    .min(5, 'Lý do hủy phiếu CLS phải có tối thiểu 5 ký tự.')
    .max(500, 'Lý do hủy tối đa 500 ký tự.'),
})
export type CancelDiagnosticOrderFormValues = z.infer<typeof cancelDiagnosticOrderSchema>

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}

function normalizeFlag(raw: unknown): ClinicalAbnormalFlag {
  if (raw === 'LOW' || raw === 'HIGH' || raw === 'ABNORMAL' || raw === 'CRITICAL') {
    return raw
  }
  return 'NORMAL'
}

export function getDiagnosticGenderBounds(
  order: DiagnosticOrderDetailDto,
): { min: number | null; max: number | null } {
  if (order.gender === 'FEMALE') {
    return {
      min: order.refMinFemale ?? order.refMinMale,
      max: order.refMaxFemale ?? order.refMaxMale,
    }
  }
  return {
    min: order.refMinMale,
    max: order.refMaxMale,
  }
}

export function evaluateNumericDiagnosticFlag(
  order: DiagnosticOrderDetailDto,
  numericValue: number | null,
  isCriticalOverride = false,
): ClinicalAbnormalFlag {
  if (numericValue === null || !Number.isFinite(numericValue)) {
    return 'NORMAL'
  }
  if (isCriticalOverride) {
    return 'CRITICAL'
  }
  const { min, max } = getDiagnosticGenderBounds(order)
  if (min !== null && numericValue < min) {
    return 'LOW'
  }
  if (max !== null && numericValue > max) {
    return 'HIGH'
  }
  return 'NORMAL'
}

export function getPanelStarterRows(
  serviceCode: string,
  gender: PatientGender,
): PanelJsonMetricRow[] {
  const code = serviceCode.toUpperCase()
  if (code.includes('CBC')) {
    return [
      { key: 'wbc', value: '', unit: 'G/L', refRange: '4.0 - 10.0', flag: 'NORMAL' },
      {
        key: 'rbc',
        value: '',
        unit: 'T/L',
        refRange: gender === 'FEMALE' ? '3.8 - 5.2' : '4.2 - 5.8',
        flag: 'NORMAL',
      },
      {
        key: 'hgb',
        value: '',
        unit: 'g/L',
        refRange: gender === 'FEMALE' ? '120 - 155' : '130 - 170',
        flag: 'NORMAL',
      },
      {
        key: 'hct',
        value: '',
        unit: '%',
        refRange: gender === 'FEMALE' ? '36 - 46' : '40 - 52',
        flag: 'NORMAL',
      },
      { key: 'plt', value: '', unit: 'G/L', refRange: '150 - 400', flag: 'NORMAL' },
    ]
  }

  if (code.includes('URINE')) {
    return [
      { key: 'glucose', value: 'Âm tính', unit: '', refRange: 'Âm tính', flag: 'NORMAL' },
      { key: 'protein', value: 'Âm tính', unit: '', refRange: 'Âm tính', flag: 'NORMAL' },
      { key: 'blood', value: 'Âm tính', unit: '', refRange: 'Âm tính', flag: 'NORMAL' },
      { key: 'leukocytes', value: 'Âm tính', unit: '', refRange: 'Âm tính', flag: 'NORMAL' },
      { key: 'ph', value: '', unit: '', refRange: '5.0 - 8.0', flag: 'NORMAL' },
      { key: 'sg', value: '', unit: '', refRange: '1.005 - 1.030', flag: 'NORMAL' },
    ]
  }

  return [{ key: '', value: '', unit: '', refRange: '', flag: 'NORMAL' }]
}

export function parsePanelJsonToRows(
  rawJson: string | null | undefined,
  serviceCode: string,
  gender: PatientGender,
): PanelJsonMetricRow[] {
  if (!rawJson || rawJson.trim().length === 0) {
    return getPanelStarterRows(serviceCode, gender)
  }

  try {
    const parsed: unknown = JSON.parse(rawJson)
    if (Array.isArray(parsed)) {
      const rows: PanelJsonMetricRow[] = []
      for (const item of parsed) {
        if (isRecord(item)) {
          const key =
            typeof item.key === 'string'
              ? item.key
              : typeof item.name === 'string'
                ? item.name
                : ''
          const val = item.value
          rows.push({
            key,
            value: val === null || val === undefined ? '' : String(val),
            unit: typeof item.unit === 'string' ? item.unit : '',
            refRange:
              typeof item.ref === 'string'
                ? item.ref
                : typeof item.refRange === 'string'
                  ? item.refRange
                  : '',
            flag: normalizeFlag(item.flag),
          })
        }
      }
      return rows.length > 0 ? rows : getPanelStarterRows(serviceCode, gender)
    }

    if (isRecord(parsed)) {
      const rows: PanelJsonMetricRow[] = []
      for (const [key, val] of Object.entries(parsed)) {
        if (isRecord(val)) {
          const rawVal = val.value
          rows.push({
            key,
            value: rawVal === null || rawVal === undefined ? '' : String(rawVal),
            unit: typeof val.unit === 'string' ? val.unit : '',
            refRange:
              typeof val.ref === 'string'
                ? val.ref
                : typeof val.refRange === 'string'
                  ? val.refRange
                  : '',
            flag: normalizeFlag(val.flag),
          })
        } else {
          rows.push({
            key,
            value: val === null || val === undefined ? '' : String(val),
            unit: '',
            refRange: '',
            flag: 'NORMAL',
          })
        }
      }
      return rows.length > 0 ? rows : getPanelStarterRows(serviceCode, gender)
    }
  } catch {
    return getPanelStarterRows(serviceCode, gender)
  }

  return getPanelStarterRows(serviceCode, gender)
}

export function serializeRowsToPanelJson(rows: readonly PanelJsonMetricRow[]): string {
  const result: Record<
    string,
    { value: number | string; unit?: string; ref?: string; flag: ClinicalAbnormalFlag }
  > = {}

  for (const row of rows) {
    const key = row.key.trim()
    if (!key) {
      continue
    }
    const rawVal = row.value.trim()
    const maybeNum =
      rawVal !== '' && /^-?\d+([.,]\d+)?$/.test(rawVal)
        ? Number(rawVal.replace(',', '.'))
        : Number.NaN
    const entry: {
      value: number | string
      unit?: string
      ref?: string
      flag: ClinicalAbnormalFlag
    } = {
      value: Number.isFinite(maybeNum) ? maybeNum : rawVal,
      flag: row.flag,
    }
    if (row.unit.trim() !== '') {
      entry.unit = row.unit.trim()
    }
    if (row.refRange.trim() !== '') {
      entry.ref = row.refRange.trim()
    }
    result[key] = entry
  }

  return JSON.stringify(result)
}

export function isValidJsonContainerText(raw: string): boolean {
  try {
    const parsed: unknown = JSON.parse(raw)
    return typeof parsed === 'object' && parsed !== null
  } catch {
    return false
  }
}

export function getDiagnosticEnumOptions(refTextNormal: string | null): string[] {
  const defaults = ['Âm tính', 'Dương tính', 'Nghi ngờ', 'Bình thường', 'Bất thường']
  if (!refTextNormal || refTextNormal.trim().length === 0) {
    return defaults
  }
  const trimmed = refTextNormal.trim()
  if (trimmed.includes('/') || trimmed.includes('|')) {
    const parts = trimmed
      .split(/[/|]/)
      .map((p) => p.trim())
      .filter((p) => p.length > 0 && p.length <= 60)
    if (parts.length >= 2) {
      return Array.from(new Set([...parts, ...defaults]))
    }
  }
  return Array.from(new Set([trimmed, ...defaults]))
}

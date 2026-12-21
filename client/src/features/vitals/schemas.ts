import { z } from 'zod'

function parseOptionalNumeric(raw: string): number | null {
  const trimmed = raw.trim()
  if (trimmed === '') {
    return null
  }
  const normalized = trimmed.replace(',', '.')
  const num = Number(normalized)
  return Number.isFinite(num) ? num : Number.NaN
}

function makeDecimalFieldSchema(label: string, min: number, max: number) {
  return z
    .string()
    .trim()
    .refine(
      (val) => {
        if (val === '') {
          return true
        }
        const n = parseOptionalNumeric(val)
        return Number.isFinite(n) && n !== null && n >= min && n <= max
      },
      { message: `${label} phải là số nằm trong khoảng từ ${min} đến ${max}.` },
    )
}

function makeIntegerFieldSchema(label: string, min: number, max: number) {
  return z
    .string()
    .trim()
    .refine(
      (val) => {
        if (val === '') {
          return true
        }
        const n = parseOptionalNumeric(val)
        return Number.isFinite(n) && n !== null && Number.isInteger(n) && n >= min && n <= max
      },
      { message: `${label} phải là số nguyên từ ${min} đến ${max}.` },
    )
}

export const upsertVitalSignsSchema = z
  .object({
    heightCm: makeDecimalFieldSchema('Chiều cao (cm)', 25.0, 250.0),
    weightKg: makeDecimalFieldSchema('Cân nặng (kg)', 0.5, 350.0),
    pulseRate: makeIntegerFieldSchema('Mạch (lần/phút)', 30, 240),
    systolicBp: makeIntegerFieldSchema('Huyết áp tâm thu (mmHg)', 40, 280),
    diastolicBp: makeIntegerFieldSchema('Huyết áp tâm trương (mmHg)', 20, 180),
    respiratoryRate: makeIntegerFieldSchema('Nhịp thở (lần/phút)', 6, 120),
    temperatureC: makeDecimalFieldSchema('Nhiệt độ (°C)', 30.0, 45.0),
    physicalClassification: z.enum(['', '1', '2', '3', '4', '5']),
    practitionerId: z.string().trim(),
    reason: z.string().trim().max(500, 'Lý do cập nhật tối đa 500 ký tự.'),
  })
  .superRefine((data, ctx) => {
    const height = parseOptionalNumeric(data.heightCm)
    const weight = parseOptionalNumeric(data.weightKg)
    const pulse = parseOptionalNumeric(data.pulseRate)
    const sys = parseOptionalNumeric(data.systolicBp)
    const dia = parseOptionalNumeric(data.diastolicBp)
    const resp = parseOptionalNumeric(data.respiratoryRate)
    const temp = parseOptionalNumeric(data.temperatureC)

    const hasAnyMetric =
      height !== null ||
      weight !== null ||
      pulse !== null ||
      sys !== null ||
      resp !== null ||
      temp !== null

    if (!hasAnyMetric) {
      ctx.addIssue({
        code: 'custom',
        path: ['heightCm'],
        message: 'Phải nhập ít nhất một chỉ số thể lực hoặc sinh hiệu.',
      })
    }

    if ((sys !== null) !== (dia !== null)) {
      ctx.addIssue({
        code: 'custom',
        path: [sys === null ? 'systolicBp' : 'diastolicBp'],
        message: 'Phải nhập đầy đủ cả huyết áp tâm thu và huyết áp tâm trương.',
      })
    } else if (
      sys !== null &&
      dia !== null &&
      Number.isFinite(sys) &&
      Number.isFinite(dia) &&
      sys <= dia
    ) {
      ctx.addIssue({
        code: 'custom',
        path: ['systolicBp'],
        message: 'Huyết áp tâm thu phải lớn hơn huyết áp tâm trương.',
      })
    }
  })

export type UpsertVitalSignsFormValues = z.infer<typeof upsertVitalSignsSchema>

export function toNullableFiniteNumber(raw: string): number | null {
  const n = parseOptionalNumeric(raw)
  if (n === null || !Number.isFinite(n)) {
    return null
  }
  return n
}

export interface LiveBmiPreview {
  bmi: number
  categoryLabel: string
  flag: 'NORMAL' | 'LOW' | 'HIGH'
}

export function calculateLiveBmi(
  heightCm: number | null,
  weightKg: number | null,
): LiveBmiPreview | null {
  if (
    heightCm === null ||
    weightKg === null ||
    !Number.isFinite(heightCm) ||
    !Number.isFinite(weightKg) ||
    heightCm <= 0 ||
    weightKg <= 0
  ) {
    return null
  }

  const heightM = heightCm / 100
  const rawBmi = weightKg / (heightM * heightM)
  const bmi = Math.round(rawBmi * 100) / 100

  if (bmi < 18.5) {
    return { bmi, categoryLabel: 'Gầy / Thiếu cân (< 18.5)', flag: 'LOW' }
  }
  if (bmi < 25.0) {
    return { bmi, categoryLabel: 'Bình thường (18.5 – 24.9)', flag: 'NORMAL' }
  }
  if (bmi < 30.0) {
    return { bmi, categoryLabel: 'Thừa cân (25.0 – 29.9)', flag: 'HIGH' }
  }
  return { bmi, categoryLabel: 'Béo phì (≥ 30.0)', flag: 'HIGH' }
}

export function getBloodPressureFlag(
  systolic: number | null,
  diastolic: number | null,
): 'NORMAL' | 'LOW' | 'HIGH' | null {
  if (systolic === null || diastolic === null) {
    return null
  }
  if (systolic >= 140 || diastolic >= 90) {
    return 'HIGH'
  }
  if (systolic < 90 || diastolic < 60) {
    return 'LOW'
  }
  return 'NORMAL'
}

export function getPulseFlag(pulse: number | null): 'NORMAL' | 'LOW' | 'HIGH' | null {
  if (pulse === null) {
    return null
  }
  if (pulse > 100) {
    return 'HIGH'
  }
  if (pulse < 60) {
    return 'LOW'
  }
  return 'NORMAL'
}

export function getTemperatureFlag(temp: number | null): 'NORMAL' | 'LOW' | 'HIGH' | null {
  if (temp === null) {
    return null
  }
  if (temp >= 37.5) {
    return 'HIGH'
  }
  if (temp < 36.0) {
    return 'LOW'
  }
  return 'NORMAL'
}

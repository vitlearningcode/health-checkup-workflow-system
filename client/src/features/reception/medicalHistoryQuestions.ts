import type { PatientGender } from '../../shared/constants/domain'
import type {
  GuardianSnapshotDto,
  MedicalHistoryPayloadDto,
  PatientSnapshotDto,
  PersonalChecklistKey,
  PersonalMedicalChecklistDto,
} from './types'

export const MEDICAL_HISTORY_SCHEMA_VERSION = 'TT25_PL24_MAU03_HIST_V1'

export interface PersonalHistoryQuestionItem {
  index: string
  key: PersonalChecklistKey
  label: string
}

export const PERSONAL_HISTORY_QUESTIONS: readonly PersonalHistoryQuestionItem[] = [
  {
    index: '01',
    key: 'q01_illness_or_injury_5y',
    label: 'Có bệnh hay bị thương trong 5 năm qua',
  },
  {
    index: '02',
    key: 'q02_neuro_or_head_injury',
    label: 'Có bệnh thần kinh hay bị thương ở đầu',
  },
  {
    index: '03',
    key: 'q03_eye_disease_or_low_vision',
    label: 'Bệnh mắt hoặc giảm thị lực (trừ trường hợp đeo kính thuốc)',
  },
  {
    index: '04',
    key: 'q04_ear_hearing_balance',
    label: 'Bệnh ở tai, giảm sức nghe hoặc thăng bằng',
  },
  {
    index: '05',
    key: 'q05_heart_disease_mi',
    label: 'Bệnh ở tim, hoặc nhồi máu cơ tim',
  },
  {
    index: '06',
    key: 'q06_cardiac_surgery_intervention',
    label:
      'Phẫu thuật can thiệp tim - mạch (thay van, bắc cầu nối, tạo hình mạch, máy tạo nhịp, đặt stent)',
  },
  {
    index: '07',
    key: 'q07_hypertension',
    label: 'Tăng huyết áp',
  },
  {
    index: '08',
    key: 'q08_dyspnea',
    label: 'Khó thở',
  },
  {
    index: '09',
    key: 'q09_lung_asthma_copd_bronchitis',
    label: 'Bệnh phổi, hen, khí phế thũng, viêm phế quản mạn tính',
  },
  {
    index: '10',
    key: 'q10_kidney_dialysis',
    label: 'Bệnh thận, lọc máu',
  },
  {
    index: '11',
    key: 'q11_alcohol_addiction',
    label: 'Nghiện rượu, bia',
  },
  {
    index: '12',
    key: 'q12_diabetes_hyperglycemia',
    label: 'Đái tháo đường hoặc kiểm soát tăng đường huyết',
  },
  {
    index: '13',
    key: 'q13_psychiatric_disorder',
    label: 'Bệnh tâm thần',
  },
  {
    index: '14',
    key: 'q14_consciousness_disorder',
    label: 'Mất ý thức, rối loạn ý thức',
  },
  {
    index: '15',
    key: 'q15_syncope_dizziness',
    label: 'Ngất, chóng mặt',
  },
  {
    index: '16',
    key: 'q16_digestive_disease',
    label: 'Bệnh tiêu hóa',
  },
  {
    index: '17',
    key: 'q17_sleep_disorder_apnea',
    label: 'Rối loạn giấc ngủ, ngừng thở khi ngủ, buồn ngủ ban ngày quá mức',
  },
  {
    index: '18',
    key: 'q18_stroke_paralysis',
    label: 'Tai biến mạch máu não hoặc liệt',
  },
  {
    index: '19',
    key: 'q19_spine_disease_injury',
    label: 'Bệnh hoặc tổn thương cột sống',
  },
  {
    index: '20',
    key: 'q20_frequent_alcohol_use',
    label: 'Sử dụng rượu, bia thường xuyên, liên tục',
  },
  {
    index: '21',
    key: 'q21_drug_substance_use',
    label: 'Sử dụng ma túy và chất gây nghiện',
  },
  {
    index: '22',
    key: 'q22_other_disease',
    label: 'Bệnh khác',
  },
] as const

export function createDefaultChecklist(): PersonalMedicalChecklistDto {
  return {
    q01_illness_or_injury_5y: false,
    q02_neuro_or_head_injury: false,
    q03_eye_disease_or_low_vision: false,
    q04_ear_hearing_balance: false,
    q05_heart_disease_mi: false,
    q06_cardiac_surgery_intervention: false,
    q07_hypertension: false,
    q08_dyspnea: false,
    q09_lung_asthma_copd_bronchitis: false,
    q10_kidney_dialysis: false,
    q11_alcohol_addiction: false,
    q12_diabetes_hyperglycemia: false,
    q13_psychiatric_disorder: false,
    q14_consciousness_disorder: false,
    q15_syncope_dizziness: false,
    q16_digestive_disease: false,
    q17_sleep_disorder_apnea: false,
    q18_stroke_paralysis: false,
    q19_spine_disease_injury: false,
    q20_frequent_alcohol_use: false,
    q21_drug_substance_use: false,
    q22_other_disease: false,
  }
}

export function createDefaultMedicalHistory(): MedicalHistoryPayloadDto {
  return {
    schemaVersion: MEDICAL_HISTORY_SCHEMA_VERSION,
    familyHistory: {
      hasDisease: false,
      details: null,
    },
    personalChecklist: createDefaultChecklist(),
    otherDiseaseDetails: null,
    currentTreatment: {
      isUnderTreatment: false,
      details: null,
    },
    obstetricHistory: null,
  }
}

export function countPositiveMedicalHistory(history: MedicalHistoryPayloadDto): number {
  let count = 0
  if (history.familyHistory.hasDisease) {
    count += 1
  }
  for (const q of PERSONAL_HISTORY_QUESTIONS) {
    if (history.personalChecklist[q.key]) {
      count += 1
    }
  }
  if (history.currentTreatment.isUnderTreatment) {
    count += 1
  }
  if (history.obstetricHistory && history.obstetricHistory.trim().length > 0) {
    count += 1
  }
  return count
}

export function normalizeMedicalHistoryForGender(
  history: MedicalHistoryPayloadDto,
  gender: PatientGender,
): MedicalHistoryPayloadDto {
  const familyDetails = history.familyHistory.hasDisease
    ? history.familyHistory.details?.trim() || null
    : null
  const treatmentDetails = history.currentTreatment.isUnderTreatment
    ? history.currentTreatment.details?.trim() || null
    : null
  const hasAnyPersonalPositive = PERSONAL_HISTORY_QUESTIONS.some(
    (q) => history.personalChecklist[q.key],
  )
  const otherDetails = hasAnyPersonalPositive ? history.otherDiseaseDetails?.trim() || null : null
  const obstetric =
    gender === 'FEMALE' ? history.obstetricHistory?.trim() || null : null

  return {
    schemaVersion: history.schemaVersion?.trim() || MEDICAL_HISTORY_SCHEMA_VERSION,
    familyHistory: {
      hasDisease: history.familyHistory.hasDisease,
      details: familyDetails,
    },
    personalChecklist: { ...history.personalChecklist },
    otherDiseaseDetails: otherDetails,
    currentTreatment: {
      isUnderTreatment: history.currentTreatment.isUnderTreatment,
      details: treatmentDetails,
    },
    obstetricHistory: obstetric,
  }
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null
}

function readNullableString(record: Record<string, unknown>, key: string): string | null {
  const val = record[key]
  if (typeof val === 'string') {
    const trimmed = val.trim()
    return trimmed.length > 0 ? trimmed : null
  }
  return null
}

export function parseMedicalHistoryJson(
  rawJson: string | null | undefined,
): MedicalHistoryPayloadDto {
  const fallback = createDefaultMedicalHistory()
  if (!rawJson || rawJson.trim().length === 0) {
    return fallback
  }

  try {
    const parsed: unknown = JSON.parse(rawJson)
    if (!isRecord(parsed)) {
      return fallback
    }

    const checklistRaw = isRecord(parsed.personalChecklist) ? parsed.personalChecklist : null
    const checklist = createDefaultChecklist()
    if (checklistRaw) {
      for (const q of PERSONAL_HISTORY_QUESTIONS) {
        if (checklistRaw[q.key] === true) {
          checklist[q.key] = true
        }
      }
    }

    const familyRaw = isRecord(parsed.familyHistory) ? parsed.familyHistory : null
    const treatmentRaw = isRecord(parsed.currentTreatment) ? parsed.currentTreatment : null

    return {
      schemaVersion:
        typeof parsed.schemaVersion === 'string' && parsed.schemaVersion.trim().length > 0
          ? parsed.schemaVersion.trim()
          : MEDICAL_HISTORY_SCHEMA_VERSION,
      familyHistory: {
        hasDisease: familyRaw?.hasDisease === true,
        details: familyRaw ? readNullableString(familyRaw, 'details') : null,
      },
      personalChecklist: checklist,
      otherDiseaseDetails: readNullableString(parsed, 'otherDiseaseDetails'),
      currentTreatment: {
        isUnderTreatment: treatmentRaw?.isUnderTreatment === true,
        details: treatmentRaw ? readNullableString(treatmentRaw, 'details') : null,
      },
      obstetricHistory: readNullableString(parsed, 'obstetricHistory'),
    }
  } catch {
    return fallback
  }
}

export function parsePatientSnapshotJson(
  rawJson: string | null | undefined,
): PatientSnapshotDto | null {
  if (!rawJson || rawJson.trim().length === 0) {
    return null
  }

  try {
    const parsed: unknown = JSON.parse(rawJson)
    if (!isRecord(parsed)) {
      return null
    }

    const genderRaw = parsed.gender === 'FEMALE' ? 'FEMALE' : 'MALE'
    return {
      citizenIdType: typeof parsed.citizenIdType === 'string' ? parsed.citizenIdType : 'CCCD',
      nationalityCode: typeof parsed.nationalityCode === 'string' ? parsed.nationalityCode : 'VN',
      citizenId: typeof parsed.citizenId === 'string' ? parsed.citizenId : '',
      citizenIdIssuedDate: readNullableString(parsed, 'citizenIdIssuedDate'),
      citizenIdIssuedPlace: readNullableString(parsed, 'citizenIdIssuedPlace'),
      fullName: typeof parsed.fullName === 'string' ? parsed.fullName : '',
      dateOfBirth: typeof parsed.dateOfBirth === 'string' ? parsed.dateOfBirth : '',
      gender: genderRaw,
      ethnicity: readNullableString(parsed, 'ethnicity'),
      bloodType: readNullableString(parsed, 'bloodType'),
      phoneNumber: readNullableString(parsed, 'phoneNumber'),
      currentProvince: readNullableString(parsed, 'currentProvince'),
      currentWard: readNullableString(parsed, 'currentWard'),
      currentStreetAddress: readNullableString(parsed, 'currentStreetAddress'),
      occupation: readNullableString(parsed, 'occupation'),
      workplaceName: readNullableString(parsed, 'workplaceName'),
    }
  } catch {
    return null
  }
}

export function parseGuardianSnapshotJson(
  rawJson: string | null | undefined,
): GuardianSnapshotDto | null {
  if (!rawJson || rawJson.trim().length === 0) {
    return null
  }

  try {
    const parsed: unknown = JSON.parse(rawJson)
    if (!isRecord(parsed)) {
      return null
    }

    const fullName = typeof parsed.fullName === 'string' ? parsed.fullName.trim() : ''
    const relationship =
      typeof parsed.relationship === 'string' ? parsed.relationship.trim() : ''
    if (fullName.length === 0 && relationship.length === 0) {
      return null
    }

    return {
      fullName,
      relationship,
      citizenId: readNullableString(parsed, 'citizenId'),
      phoneNumber: readNullableString(parsed, 'phoneNumber'),
    }
  } catch {
    return null
  }
}

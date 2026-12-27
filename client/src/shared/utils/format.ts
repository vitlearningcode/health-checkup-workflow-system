const vndNumberFormatter = new Intl.NumberFormat('vi-VN', {
  maximumFractionDigits: 0,
})

const dateOnlyPattern = /^(\d{4})-(\d{2})-(\d{2})$/

export function formatCurrencyVnd(amount: number | null | undefined): string {
  if (amount === null || amount === undefined || Number.isNaN(amount)) {
    return '0 đ'
  }
  return `${vndNumberFormatter.format(amount)} đ`
}

export function formatDate(value: string | Date | null | undefined): string {
  if (!value) {
    return '—'
  }

  if (typeof value === 'string') {
    const trimmed = value.trim()
    const match = dateOnlyPattern.exec(trimmed)
    if (match) {
      return `${match[3]}/${match[2]}/${match[1]}`
    }
    const parsed = new Date(trimmed)
    if (Number.isNaN(parsed.getTime())) {
      return trimmed
    }
    return formatDateObject(parsed)
  }

  if (Number.isNaN(value.getTime())) {
    return '—'
  }
  return formatDateObject(value)
}

export function formatDateTime(value: string | Date | null | undefined): string {
  if (!value) {
    return '—'
  }
  const parsed = typeof value === 'string' ? new Date(value) : value
  if (Number.isNaN(parsed.getTime())) {
    return typeof value === 'string' ? value : '—'
  }
  const dd = String(parsed.getDate()).padStart(2, '0')
  const mm = String(parsed.getMonth() + 1).padStart(2, '0')
  const yyyy = parsed.getFullYear()
  const hh = String(parsed.getHours()).padStart(2, '0')
  const min = String(parsed.getMinutes()).padStart(2, '0')
  return `${dd}/${mm}/${yyyy} ${hh}:${min}`
}

export function formatDateTimeSeconds(value: string | Date | null | undefined): string {
  if (!value) {
    return '—'
  }
  const parsed = typeof value === 'string' ? new Date(value) : value
  if (Number.isNaN(parsed.getTime())) {
    return typeof value === 'string' ? value : '—'
  }
  const dd = String(parsed.getDate()).padStart(2, '0')
  const mm = String(parsed.getMonth() + 1).padStart(2, '0')
  const yyyy = parsed.getFullYear()
  const hh = String(parsed.getHours()).padStart(2, '0')
  const min = String(parsed.getMinutes()).padStart(2, '0')
  const sec = String(parsed.getSeconds()).padStart(2, '0')
  return `${dd}/${mm}/${yyyy} ${hh}:${min}:${sec}`
}

function formatDateObject(d: Date): string {
  const dd = String(d.getDate()).padStart(2, '0')
  const mm = String(d.getMonth() + 1).padStart(2, '0')
  const yyyy = d.getFullYear()
  return `${dd}/${mm}/${yyyy}`
}

export function getTodayIsoDate(): string {
  const now = new Date()
  const yyyy = now.getFullYear()
  const mm = String(now.getMonth() + 1).padStart(2, '0')
  const dd = String(now.getDate()).padStart(2, '0')
  return `${yyyy}-${mm}-${dd}`
}

export function calculateAgeYears(dob: string | null | undefined): number | null {
  if (!dob) {
    return null
  }
  const trimmed = dob.trim()
  const match = dateOnlyPattern.exec(trimmed)
  let birthYear: number
  let birthMonth: number
  let birthDay: number

  if (match) {
    birthYear = Number(match[1])
    birthMonth = Number(match[2]) - 1
    birthDay = Number(match[3])
  } else {
    const parsed = new Date(trimmed)
    if (Number.isNaN(parsed.getTime())) {
      return null
    }
    birthYear = parsed.getFullYear()
    birthMonth = parsed.getMonth()
    birthDay = parsed.getDate()
  }

  const today = new Date()
  let age = today.getFullYear() - birthYear
  const monthDiff = today.getMonth() - birthMonth
  if (monthDiff < 0 || (monthDiff === 0 && today.getDate() < birthDay)) {
    age -= 1
  }
  return age >= 0 ? age : null
}

export type LicenseValidityStatus = 'valid' | 'expiring_soon' | 'expired' | 'permanent'

export function getLicenseExpiryStatus(
  expiryDate: string | null | undefined,
  warningDays = 90,
): { status: LicenseValidityStatus; daysRemaining: number | null } {
  if (!expiryDate) {
    return { status: 'permanent', daysRemaining: null }
  }

  const match = dateOnlyPattern.exec(expiryDate.trim())
  const target = match
    ? new Date(Number(match[1]), Number(match[2]) - 1, Number(match[3]), 23, 59, 59)
    : new Date(expiryDate)

  if (Number.isNaN(target.getTime())) {
    return { status: 'valid', daysRemaining: null }
  }

  const now = new Date()
  const todayMidnight = new Date(now.getFullYear(), now.getMonth(), now.getDate(), 0, 0, 0)
  const diffMs = target.getTime() - todayMidnight.getTime()
  const daysRemaining = Math.floor(diffMs / (1000 * 60 * 60 * 24))

  if (daysRemaining < 0) {
    return { status: 'expired', daysRemaining }
  }
  if (daysRemaining <= warningDays) {
    return { status: 'expiring_soon', daysRemaining }
  }
  return { status: 'valid', daysRemaining }
}

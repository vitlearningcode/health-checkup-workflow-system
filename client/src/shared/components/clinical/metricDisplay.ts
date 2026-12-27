const metricWithUnitPattern =
  /^([+-]?\d+(?:[.,]\d+)?(?:\s*\/\s*\d+(?:[.,]\d+)?)?)\s+(.+)$/

export function splitMetricDisplay(raw: string | null | undefined): {
  valuePart: string
  unitPart: string | null
} {
  if (!raw) {
    return { valuePart: '—', unitPart: null }
  }
  const trimmed = raw.trim()
  if (!trimmed) {
    return { valuePart: '—', unitPart: null }
  }
  const match = metricWithUnitPattern.exec(trimmed)
  if (match?.[1] && match[2]) {
    return {
      valuePart: match[1].trim(),
      unitPart: match[2].trim(),
    }
  }
  return { valuePart: trimmed, unitPart: null }
}

import { useMemo } from 'react'
import {
  AbnormalFlagBadge,
  ClinicalMetricValue,
  splitMetricDisplay,
} from '../../../shared/components/clinical'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '../../../shared/components/ui'
import {
  getClinicalEnumValueLabel,
  getClinicalSourceTypeLabel,
  getDiagnosticCategoryLabel,
} from '../../../shared/constants/domain'
import { parseEnumOptionsJson } from '../../catalog/schemas'
import type { AbnormalHighlightDto, ConclusionReviewStationDto } from '../types'

const NUMERIC_VALUE_PATTERN = /^[+-]?\d+(?:[.,]\d+)?(?:\s*\/\s*\d+(?:[.,]\d+)?)?$/

export function AbnormalHighlightsCard({
  highlights,
  stations,
}: {
  highlights: readonly AbnormalHighlightDto[]
  stations?: readonly ConclusionReviewStationDto[]
}) {
  const { paramEnumMap, anyEnumMap } = useMemo(() => {
    const byParam = new Map<string, Map<string, string>>()
    const fallbackByCode = new Map<string, string>()

    if (stations) {
      for (const station of stations) {
        for (const param of station.parameters) {
          if (!param.enumOptionsJson) {
            continue
          }
          const options = parseEnumOptionsJson(param.enumOptionsJson)
          if (options.length === 0) {
            continue
          }
          let optionMap = byParam.get(param.paramCode)
          if (!optionMap) {
            optionMap = new Map<string, string>()
            byParam.set(param.paramCode, optionMap)
          }
          for (const option of options) {
            if (!optionMap.has(option.code)) {
              optionMap.set(option.code, option.label)
            }
            if (!fallbackByCode.has(option.code)) {
              fallbackByCode.set(option.code, option.label)
            }
          }
        }
      }
    }

    return { paramEnumMap: byParam, anyEnumMap: fallbackByCode }
  }, [stations])

  return (
    <Card>
      <CardHeader>
        <div>
          <CardTitle>Điểm bất thường cần lưu ý</CardTitle>
          <CardDescription>
            Tổng hợp tự động các chỉ số vượt ngưỡng từ thể lực, khám chuyên khoa và cận lâm sàng
          </CardDescription>
        </div>
        {highlights.length > 0 && (
          <span className="inline-flex items-center rounded-sm border border-[#FECDD3] bg-[#FFF1F2] px-2 py-0.5 text-[11.5px] font-medium text-[#BE123C]">
            <span className="font-mono tabular-nums">{highlights.length}</span>
            <span className="ml-1">chỉ số bất thường</span>
          </span>
        )}
      </CardHeader>

      {highlights.length === 0 ? (
        <CardContent className="py-3.5 text-[13px] text-slate-600">
          Không ghi nhận chỉ số bất thường vượt ngưỡng.
        </CardContent>
      ) : (
        <div className="overflow-x-auto">
          <table className="w-full border-collapse text-left text-[13px]">
            <thead className="border-b border-[#E2E8F0] bg-[#F8FAFC] text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
              <tr>
                <th className="px-3 py-2">Nguồn ghi nhận</th>
                <th className="px-3 py-2">Chỉ số / Dịch vụ</th>
                <th className="px-3 py-2 text-right">Kết quả</th>
                <th className="px-3 py-2 text-right">Mức cảnh báo</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {highlights.map((item, idx) => {
                const trimmedValue = item.valueDisplay.trim()
                const isClinicalSource =
                  item.sourceType === 'CLINICAL_OBSERVATION' ||
                  item.sourceType === 'CLINICAL_STATION'
                const resolvedValueDisplay =
                  paramEnumMap.get(item.code)?.get(trimmedValue) ??
                  (isClinicalSource ? anyEnumMap.get(trimmedValue) : undefined) ??
                  getClinicalEnumValueLabel(trimmedValue) ??
                  item.valueDisplay

                const { valuePart, unitPart } = splitMetricDisplay(resolvedValueDisplay)
                const isNumericMetric =
                  unitPart !== null || NUMERIC_VALUE_PATTERN.test(valuePart)

                const sourceDetail =
                  item.sourceType === 'DIAGNOSTIC_ORDER'
                    ? getDiagnosticCategoryLabel(item.sourceName)
                    : item.sourceName || getClinicalSourceTypeLabel(item.sourceType)

                return (
                  <tr
                    key={`${item.sourceType}-${item.code}-${idx}`}
                    className="bg-[#FFFBFB] hover:bg-[#FFF1F2]/40"
                  >
                    <td className="px-3 py-2 text-xs text-slate-600">
                      <p className="font-medium text-slate-700">{sourceDetail}</p>
                      <p className="text-[11px] text-slate-500">
                        {getClinicalSourceTypeLabel(item.sourceType)}
                      </p>
                    </td>
                    <td className="px-3 py-2 font-medium text-slate-900">{item.label}</td>
                    <td className="px-3 py-2 text-right">
                      {isNumericMetric ? (
                        <ClinicalMetricValue
                          value={valuePart}
                          unit={unitPart}
                          valueClassName="text-[13px] text-[#BE123C]"
                        />
                      ) : (
                        <span className="inline-block text-right text-[12.5px] leading-snug font-semibold text-[#BE123C]">
                          {valuePart}
                        </span>
                      )}
                    </td>
                    <td className="px-3 py-2 text-right whitespace-nowrap">
                      <AbnormalFlagBadge flag={item.abnormalFlag} />
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      )}
    </Card>
  )
}

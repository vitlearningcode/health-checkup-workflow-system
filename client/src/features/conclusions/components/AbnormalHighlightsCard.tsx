import {
  AbnormalFlagBadge,
  ClinicalMetricValue,
  splitMetricDisplay,
} from '../../../shared/components/clinical'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '../../../shared/components/ui'
import {
  getClinicalSourceTypeLabel,
  getDiagnosticCategoryLabel,
} from '../../../shared/constants/domain'
import type { AbnormalHighlightDto } from '../types'

export function AbnormalHighlightsCard({
  highlights,
}: {
  highlights: readonly AbnormalHighlightDto[]
}) {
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
                <th className="px-3.5 py-2">Nguồn ghi nhận</th>
                <th className="px-3.5 py-2">Chỉ số / Dịch vụ</th>
                <th className="px-3.5 py-2 text-right">Kết quả</th>
                <th className="px-3.5 py-2 text-right">Mức cảnh báo</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {highlights.map((item, idx) => {
                const { valuePart, unitPart } = splitMetricDisplay(item.valueDisplay)
                const sourceDetail =
                  item.sourceType === 'DIAGNOSTIC_ORDER'
                    ? getDiagnosticCategoryLabel(item.sourceName)
                    : item.sourceName || getClinicalSourceTypeLabel(item.sourceType)

                return (
                  <tr
                    key={`${item.sourceType}-${item.code}-${idx}`}
                    className="bg-[#FFFBFB] hover:bg-[#FFF1F2]/40"
                  >
                    <td className="px-3.5 py-2 whitespace-nowrap text-xs text-slate-600">
                      <p className="font-medium text-slate-700">{sourceDetail}</p>
                      <p className="text-[11px] text-slate-400">
                        {getClinicalSourceTypeLabel(item.sourceType)}
                      </p>
                    </td>
                    <td className="px-3.5 py-2 font-medium text-slate-900">{item.label}</td>
                    <td className="px-3.5 py-2 text-right whitespace-nowrap">
                      <ClinicalMetricValue
                        value={valuePart}
                        unit={unitPart}
                        valueClassName="text-[13px] text-[#BE123C]"
                      />
                    </td>
                    <td className="px-3.5 py-2 text-right whitespace-nowrap">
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

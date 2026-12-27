import { Fragment } from 'react'
import { AbnormalFlagBadge, ClinicalMetricValue } from '../../../shared/components/clinical'
import {
  Badge,
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from '../../../shared/components/ui'
import {
  getDiagnosticCategoryLabel,
  getDiagnosticOrderStatusBadgeVariant,
  getDiagnosticOrderStatusLabel,
  type PatientGender,
} from '../../../shared/constants/domain'
import { cn } from '../../../shared/utils/cn'
import { formatDateTime } from '../../../shared/utils/format'
import { parsePanelJsonToRows } from '../../diagnostics-worklist/schemas'
import type { DiagnosticOrderSummaryDto } from '../../reception/types'

export function DiagnosticsReviewSection({
  orders,
  patientGender,
}: {
  orders: readonly DiagnosticOrderSummaryDto[]
  patientGender: PatientGender
}) {
  return (
    <Card>
      <CardHeader>
        <div>
          <CardTitle>Kết quả Cận lâm sàng ({orders.length})</CardTitle>
          <CardDescription>
            Bao gồm xét nghiệm, thăm dò chức năng và chẩn đoán hình ảnh trong gói và chỉ định bổ sung
          </CardDescription>
        </div>
      </CardHeader>

      {orders.length === 0 ? (
        <CardContent className="py-4 text-[13px] text-slate-500">
          Hồ sơ này không có chỉ định cận lâm sàng.
        </CardContent>
      ) : (
        <div className="overflow-x-auto">
          <table className="w-full border-collapse text-left text-[13px]">
            <thead className="border-b border-[#E2E8F0] bg-[#F8FAFC] text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
              <tr>
                <th className="px-3.5 py-2">Dịch vụ cận lâm sàng</th>
                <th className="px-3.5 py-2">Kết quả</th>
                <th className="px-3.5 py-2">Khoảng tham chiếu</th>
                <th className="px-3.5 py-2">Đánh giá</th>
                <th className="px-3.5 py-2 text-right">Trạng thái</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {orders.map((ord) => {
                const isAbnormal =
                  Boolean(ord.abnormalFlag) && ord.abnormalFlag !== 'NORMAL'
                const hasPanelDetails = Boolean(
                  ord.resultDetailsJson && ord.resultDetailsJson.trim() !== '',
                )
                const panelRows = hasPanelDetails
                  ? parsePanelJsonToRows(ord.resultDetailsJson, ord.serviceCode, patientGender).filter(
                      (r) => r.key.trim() !== '' && r.value.trim() !== '',
                    )
                  : []

                return (
                  <Fragment key={ord.id}>
                    <tr className={cn(isAbnormal && 'bg-[#FFFBFB]')}>
                      <td className="px-3.5 py-2.5 align-top">
                        <div className="flex flex-wrap items-center gap-1.5">
                          <span className="font-medium text-slate-900">
                            {ord.serviceNameSnapshot}
                          </span>
                          {ord.orderSource === 'DOCTOR_SUPPLEMENTAL' && (
                            <span className="rounded-sm border border-slate-300 bg-white px-1.5 py-0.5 text-[10.5px] font-medium text-slate-600">
                              Chỉ định bổ sung
                            </span>
                          )}
                        </div>
                        <p className="mt-0.5 text-[11.5px] text-slate-500">
                          {getDiagnosticCategoryLabel(ord.category)}
                          {ord.resultedAt && (
                            <span className="ml-1.5 font-mono text-[11px] text-slate-400 tabular-nums">
                              · {formatDateTime(ord.resultedAt)}
                            </span>
                          )}
                        </p>
                      </td>

                      <td className="px-3.5 py-2.5 align-top">
                        {ord.resultNumeric !== null ? (
                          <ClinicalMetricValue
                            value={ord.resultNumeric}
                            unit={ord.unitSnapshot}
                            valueClassName={isAbnormal ? 'text-[#BE123C]' : 'text-slate-900'}
                          />
                        ) : ord.resultText && ord.resultText.trim() !== '' ? (
                          <span
                            className={cn(
                              'text-[13px]',
                              isAbnormal ? 'font-medium text-[#BE123C]' : 'text-slate-800',
                            )}
                          >
                            {ord.resultText}
                          </span>
                        ) : panelRows.length > 0 ? (
                          <span className="text-xs text-slate-500">
                            Xem bảng {panelRows.length} chỉ số bên dưới
                          </span>
                        ) : (
                          <span className="text-slate-400">—</span>
                        )}
                      </td>

                      <td className="px-3.5 py-2.5 align-top font-mono text-xs text-slate-500 tabular-nums">
                        {ord.refRangeSnapshot ?? '—'}
                      </td>

                      <td className="px-3.5 py-2.5 align-top whitespace-nowrap">
                        {ord.status === 'RESULTED' ? (
                          <AbnormalFlagBadge flag={ord.abnormalFlag} showNormalText />
                        ) : (
                          <span className="text-xs text-slate-400">—</span>
                        )}
                      </td>

                      <td className="px-3.5 py-2.5 text-right align-top whitespace-nowrap">
                        {ord.status !== 'RESULTED' ? (
                          <Badge variant={getDiagnosticOrderStatusBadgeVariant(ord.status)} withDot>
                            {getDiagnosticOrderStatusLabel(ord.status)}
                          </Badge>
                        ) : (
                          <span className="text-xs text-slate-500">Đã có kết quả</span>
                        )}
                      </td>
                    </tr>

                    {panelRows.length > 0 && (
                      <tr className="bg-[#FAFBFC]">
                        <td colSpan={5} className="px-4 py-2">
                          <div className="overflow-hidden rounded-sm border border-[#E2E8F0] bg-white">
                            <table className="w-full border-collapse text-left text-xs">
                              <thead className="border-b border-[#E2E8F0] bg-[#F8FAFC] text-[10.5px] font-semibold tracking-wider text-slate-500 uppercase">
                                <tr>
                                  <th className="px-2.5 py-1.5">Chỉ số thành phần</th>
                                  <th className="px-2.5 py-1.5 text-right">Kết quả</th>
                                  <th className="px-2.5 py-1.5">Khoảng tham chiếu</th>
                                  <th className="px-2.5 py-1.5 text-right">Đánh giá</th>
                                </tr>
                              </thead>
                              <tbody className="divide-y divide-slate-100">
                                {panelRows.map((row, rowIdx) => {
                                  const rowAbnormal = row.flag !== 'NORMAL'
                                  return (
                                    <tr
                                      key={`${ord.id}-${row.key}-${rowIdx}`}
                                      className={cn(rowAbnormal && 'bg-[#FFFBFB]')}
                                    >
                                      <td className="px-2.5 py-1.5 font-mono text-[11.5px] font-medium text-slate-700 uppercase">
                                        {row.key}
                                      </td>
                                      <td className="px-2.5 py-1.5 text-right whitespace-nowrap">
                                        <ClinicalMetricValue
                                          value={row.value}
                                          unit={row.unit || null}
                                          valueClassName={cn(
                                            'text-xs',
                                            rowAbnormal ? 'text-[#BE123C]' : 'text-slate-900',
                                          )}
                                        />
                                      </td>
                                      <td className="px-2.5 py-1.5 font-mono text-[11.5px] text-slate-500 tabular-nums">
                                        {row.refRange || '—'}
                                      </td>
                                      <td className="px-2.5 py-1.5 text-right whitespace-nowrap">
                                        <AbnormalFlagBadge flag={row.flag} />
                                      </td>
                                    </tr>
                                  )
                                })}
                              </tbody>
                            </table>
                          </div>
                        </td>
                      </tr>
                    )}
                  </Fragment>
                )
              })}
            </tbody>
          </table>
        </div>
      )}
    </Card>
  )
}

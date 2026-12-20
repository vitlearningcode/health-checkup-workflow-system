import { Printer } from 'lucide-react'
import { useEffect, useMemo } from 'react'
import { useAuth } from '../../../app/useAuth'
import { extractApiErrorMessage } from '../../../shared/api/problemDetails'
import { Alert, Button, Modal, PageLoader } from '../../../shared/components/ui'
import {
  EXAM_PURPOSE_LABELS,
  PAYMENT_METHOD_LABELS,
  PAYMENT_STATUS_LABELS,
} from '../../../shared/constants/domain'
import { formatCurrencyVnd, formatDateTime } from '../../../shared/utils/format'
import { useExamCaseDetailQuery } from '../../reception/hooks'
import { parsePatientSnapshotJson } from '../../reception/medicalHistoryQuestions'
import { useBillingPaymentDetailQuery } from '../hooks'

export interface PaymentReceiptModalProps {
  paymentId: string | null
  cashierNote?: string
  onClose: () => void
}

export function PaymentReceiptModal({
  paymentId,
  cashierNote,
  onClose,
}: PaymentReceiptModalProps) {
  const { user } = useAuth()
  const paymentQuery = useBillingPaymentDetailQuery(paymentId ?? undefined)
  const payment = paymentQuery.data
  const caseQuery = useExamCaseDetailQuery(payment?.examCaseId)
  const examCase = caseQuery.data

  useEffect(() => {
    if (!paymentId) {
      return
    }
    document.body.classList.add('printing-receipt-modal')
    return () => {
      document.body.classList.remove('printing-receipt-modal')
    }
  }, [paymentId])

  const snapshot = useMemo(
    () => parsePatientSnapshotJson(examCase?.patientSnapshotJson),
    [examCase?.patientSnapshotJson],
  )

  if (!paymentId) {
    return null
  }

  const extraStations = (examCase?.stations ?? []).filter(
    (s) => s.orderSource !== 'PACKAGE_MANDATORY',
  )
  const extraDiagnostics = (examCase?.diagnosticOrders ?? []).filter(
    (o) => o.orderSource !== 'PACKAGE_MANDATORY' && o.status !== 'CANCELLED',
  )

  return (
    <Modal
      isOpen
      onClose={onClose}
      size="lg"
      title={payment ? `Phiếu thu — ${payment.receiptCode}` : 'Chi tiết Phiếu thu'}
      description="Biên lai Xác nhận thanh toán đầu vào (chuẩn Mẫu y tế)"
      footer={
        <>
          <Button variant="outline" className="no-print" onClick={onClose}>
            Đóng
          </Button>
          <Button
            variant="primary"
            className="no-print"
            leftIcon={<Printer className="h-4 w-4" />}
            disabled={!payment}
            onClick={() => window.print()}
          >
            In phiếu thu
          </Button>
        </>
      }
    >
      {paymentQuery.isLoading ? (
        <PageLoader message="Đang tải biên lai..." />
      ) : paymentQuery.isError || !payment ? (
        <Alert variant="error" title="Không tải được biên lai">
          {extractApiErrorMessage(paymentQuery.error)}
        </Alert>
      ) : (
        <div
          id="ksk-printable-receipt"
          className="rounded-md border border-[#E2E8F0] bg-white p-6 text-slate-900"
        >
          {/* Clinic Header */}
          <div className="flex flex-wrap items-start justify-between gap-4 border-b border-slate-300 pb-4">
            <div>
              <p className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
                CƠ SỞ KHÁM SỨC KHỎE · HEALTHCHECK KSK
              </p>
              <h2 className="mt-1 text-lg font-bold tracking-tight text-slate-900 uppercase">
                PHIẾU THU THANH TOÁN ĐẦU VÀO
              </h2>
              <p className="text-xs text-slate-500">
                Chuẩn quy trình Khám sức khỏe (TT 25/2026/TT-BYT)
              </p>
            </div>

            <div className="text-right text-xs">
              <p className="text-slate-500">Mã biên lai</p>
              <p className="font-mono text-[15px] font-bold text-[#0F766E] tabular-nums">
                {payment.receiptCode}
              </p>
              <p className="mt-1 font-mono text-[11px] text-slate-500 tabular-nums">
                {formatDateTime(payment.confirmedAt)}
              </p>
            </div>
          </div>

          {/* Payer Info */}
          <div className="mt-4 grid grid-cols-1 gap-2 text-[13px] sm:grid-cols-2">
            <div>
              <span className="text-slate-500">Người nộp tiền: </span>
              <span className="font-semibold text-slate-900">
                {snapshot?.fullName ?? 'Đang tải...'}
              </span>
            </div>
            <div>
              <span className="text-slate-500">Số CCCD: </span>
              <span className="font-mono font-medium text-slate-900 tabular-nums">
                {snapshot?.citizenId ?? '—'}
              </span>
            </div>
            <div>
              <span className="text-slate-500">Mã hồ sơ KSK: </span>
              <span className="font-mono font-semibold text-slate-900">
                {examCase?.caseCode ?? payment.examCaseId}
              </span>
            </div>
            <div>
              <span className="text-slate-500">Phương thức: </span>
              <span className="font-semibold text-slate-900">
                {PAYMENT_METHOD_LABELS[payment.paymentMethod]}
              </span>
            </div>
            <div>
              <span className="text-slate-500">Trạng thái: </span>
              <span className="font-semibold text-emerald-700">
                {PAYMENT_STATUS_LABELS[payment.status]}
              </span>
            </div>
            <div>
              <span className="text-slate-500">Thu ngân xác nhận: </span>
              <span className="font-medium text-slate-900">
                {payment.confirmedBy === user?.id
                  ? user.fullName
                  : payment.confirmedBy.slice(0, 8)}
              </span>
            </div>
          </div>

          {/* Line Items */}
          <div className="mt-5 overflow-hidden rounded-md border border-slate-300">
            <table className="w-full border-collapse text-left text-[12.5px]">
              <thead className="border-b border-slate-300 bg-slate-50 text-[11px] font-semibold text-slate-600 uppercase">
                <tr>
                  <th className="w-12 px-3 py-2">STT</th>
                  <th className="px-3 py-2">Nội dung thu phí</th>
                  <th className="px-3 py-2 text-right">Thành tiền (VND)</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-200">
                {examCase ? (
                  <>
                    {examCase.packagePriceSnapshot > 0 && (
                      <tr>
                        <td className="px-3 py-2 font-mono text-xs text-slate-500 tabular-nums">
                          01
                        </td>
                        <td className="px-3 py-2">
                          <p className="font-medium text-slate-900">
                            {examCase.servicePackageName ?? EXAM_PURPOSE_LABELS[examCase.purposeType]}
                          </p>
                          <p className="text-[11px] text-slate-500">Gói khám sức khỏe trọn gói</p>
                        </td>
                        <td className="px-3 py-2 text-right font-mono font-medium tabular-nums">
                          {formatCurrencyVnd(examCase.packagePriceSnapshot)}
                        </td>
                      </tr>
                    )}

                    {extraStations.map((st, idx) => {
                      const offset = examCase.packagePriceSnapshot > 0 ? 2 : 1
                      return (
                        <tr key={st.id}>
                          <td className="px-3 py-2 font-mono text-xs text-slate-500 tabular-nums">
                            {String(idx + offset).padStart(2, '0')}
                          </td>
                          <td className="px-3 py-2">
                            <p className="font-medium text-slate-900">{st.specialtyName}</p>
                            <p className="text-[11px] text-slate-500">
                              Chuyên khoa lẻ · {st.specialtyCode}
                            </p>
                          </td>
                          <td className="px-3 py-2 text-right font-mono font-medium tabular-nums">
                            {formatCurrencyVnd(st.priceSnapshot)}
                          </td>
                        </tr>
                      )
                    })}

                    {extraDiagnostics.map((ord, idx) => {
                      const offset =
                        (examCase.packagePriceSnapshot > 0 ? 2 : 1) + extraStations.length
                      return (
                        <tr key={ord.id}>
                          <td className="px-3 py-2 font-mono text-xs text-slate-500 tabular-nums">
                            {String(idx + offset).padStart(2, '0')}
                          </td>
                          <td className="px-3 py-2">
                            <p className="font-medium text-slate-900">{ord.serviceNameSnapshot}</p>
                            <p className="text-[11px] text-slate-500">
                              Dịch vụ CLS · {ord.serviceCode}
                            </p>
                          </td>
                          <td className="px-3 py-2 text-right font-mono font-medium tabular-nums">
                            {formatCurrencyVnd(ord.priceSnapshot)}
                          </td>
                        </tr>
                      )
                    })}
                  </>
                ) : (
                  <tr>
                    <td className="px-3 py-2 font-mono text-xs text-slate-500">01</td>
                    <td className="px-3 py-2 font-medium text-slate-900">
                      Thanh toán đầu vào hồ sơ khám sức khỏe
                    </td>
                    <td className="px-3 py-2 text-right font-mono font-medium tabular-nums">
                      {formatCurrencyVnd(payment.amount)}
                    </td>
                  </tr>
                )}
              </tbody>
              <tfoot className="border-t border-slate-300 bg-slate-50">
                <tr>
                  <td colSpan={2} className="px-3 py-2.5 text-right text-[13px] font-bold">
                    Tổng cộng đã thu
                  </td>
                  <td className="px-3 py-2.5 text-right font-mono text-[15px] font-bold text-[#0F766E] tabular-nums">
                    {formatCurrencyVnd(payment.amount)}
                  </td>
                </tr>
              </tfoot>
            </table>
          </div>

          {cashierNote && cashierNote.trim().length > 0 && (
            <p className="mt-3 text-xs text-slate-700">
              <strong>Ghi chú thu ngân:</strong> {cashierNote}
            </p>
          )}

          {/* Signatures */}
          <div className="mt-8 grid grid-cols-2 gap-6 text-center text-xs">
            <div>
              <p className="font-semibold text-slate-800 uppercase">Người nộp tiền</p>
              <p className="mt-0.5 text-[11px] text-slate-500">(Ký, ghi rõ họ tên)</p>
              <div className="h-14" />
              <p className="font-medium text-slate-800">{snapshot?.fullName ?? ''}</p>
            </div>
            <div>
              <p className="font-semibold text-slate-800 uppercase">Thu ngân xác nhận</p>
              <p className="mt-0.5 text-[11px] text-slate-500">(Ký, ghi rõ họ tên)</p>
              <div className="h-14" />
              <p className="font-medium text-slate-800">
                {payment.confirmedBy === user?.id ? user.fullName : ''}
              </p>
            </div>
          </div>
        </div>
      )}
    </Modal>
  )
}

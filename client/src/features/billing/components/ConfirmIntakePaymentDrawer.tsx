import { zodResolver } from '@hookform/resolvers/zod'
import { CheckCircle2 } from 'lucide-react'
import { useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { extractApiErrorMessage } from '../../../shared/api/problemDetails'
import {
  Alert,
  Button,
  Input,
  Modal,
  PageLoader,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
  useToast,
} from '../../../shared/components/ui'
import {
  EXAM_PURPOSE_LABELS,
  INTAKE_PAYMENT_METHODS,
  PATIENT_GENDER_LABELS,
  PAYMENT_METHOD_LABELS,
} from '../../../shared/constants/domain'
import { cn } from '../../../shared/utils/cn'
import { formatCurrencyVnd, formatDate } from '../../../shared/utils/format'
import { useExamCaseDetailQuery } from '../../reception/hooks'
import { useConfirmIntakePaymentMutation } from '../hooks'
import { confirmPaymentSchema, type ConfirmPaymentFormValues } from '../schemas'
import type { BillingPaymentDto, PendingBillingCaseDto } from '../types'

export interface ConfirmIntakePaymentDrawerProps {
  pendingCase: PendingBillingCaseDto | null
  onClose: () => void
  onPaymentConfirmed: (payment: BillingPaymentDto, cashierNote: string) => void
}

export function ConfirmIntakePaymentDrawer({
  pendingCase,
  onClose,
  onPaymentConfirmed,
}: ConfirmIntakePaymentDrawerProps) {
  if (!pendingCase) {
    return null
  }

  return (
    <ConfirmIntakePaymentDrawerInner
      key={pendingCase.examCaseId}
      pendingCase={pendingCase}
      onClose={onClose}
      onPaymentConfirmed={onPaymentConfirmed}
    />
  )
}

function ConfirmIntakePaymentDrawerInner({
  pendingCase,
  onClose,
  onPaymentConfirmed,
}: {
  pendingCase: PendingBillingCaseDto
  onClose: () => void
  onPaymentConfirmed: (payment: BillingPaymentDto, cashierNote: string) => void
}) {
  const toast = useToast()
  const detailQuery = useExamCaseDetailQuery(pendingCase.examCaseId)
  const confirmMutation = useConfirmIntakePaymentMutation()
  const [submitError, setSubmitError] = useState<string | null>(null)

  const {
    register,
    handleSubmit,
    control,
    setValue,
    formState: { errors },
  } = useForm<ConfirmPaymentFormValues>({
    resolver: zodResolver(confirmPaymentSchema),
    defaultValues: {
      paymentMethod: 'CASH',
      cashierNote: '',
    },
  })

  const selectedMethod = useWatch({ control, name: 'paymentMethod' })
  const detail = detailQuery.data

  const extraStations = (detail?.stations ?? []).filter(
    (s) => s.orderSource !== 'PACKAGE_MANDATORY',
  )
  const extraDiagnostics = (detail?.diagnosticOrders ?? []).filter(
    (o) => o.orderSource !== 'PACKAGE_MANDATORY' && o.status !== 'CANCELLED',
  )

  const onSubmit = async (values: ConfirmPaymentFormValues) => {
    setSubmitError(null)
    try {
      const created = await confirmMutation.mutateAsync({
        examCaseId: pendingCase.examCaseId,
        paymentMethod: values.paymentMethod,
        amount: pendingCase.totalAmount,
      })

      toast.success(
        `Đã xác nhận thanh toán đầu vào (${created.receiptCode}) — Mở khóa hồ sơ ${pendingCase.caseCode} sang Đang khám.`,
      )
      onPaymentConfirmed(created, values.cashierNote.trim())
    } catch (err: unknown) {
      setSubmitError(extractApiErrorMessage(err, 'Không thể xác nhận thanh toán đầu vào.'))
    }
  }

  return (
    <Modal
      isOpen
      variant="drawer"
      size="lg"
      onClose={onClose}
      title="Xác nhận thanh toán đầu vào"
      description={`Hồ sơ ${pendingCase.caseCode} · ${pendingCase.patientFullName}`}
      preventClose={confirmMutation.isPending}
      footer={
        <>
          <Button variant="outline" onClick={onClose} disabled={confirmMutation.isPending}>
            Đóng
          </Button>
          <Button
            type="submit"
            form="confirm-intake-payment-form"
            variant="primary"
            isLoading={confirmMutation.isPending}
            leftIcon={<CheckCircle2 className="h-4 w-4" />}
          >
            Xác nhận thu {formatCurrencyVnd(pendingCase.totalAmount)}
          </Button>
        </>
      }
    >
      <div className="space-y-4">
        {submitError && (
          <Alert variant="error" title="Không thể xác nhận thanh toán">
            {submitError}
          </Alert>
        )}

        {/* Case & Patient Summary */}
        <div className="divide-y divide-slate-100 rounded-md border border-[#E2E8F0] bg-[#FAFBFC] text-[12.5px]">
          <div className="flex items-center justify-between gap-2 px-3.5 py-2">
            <span className="text-slate-500">Mã hồ sơ</span>
            <span className="font-mono font-semibold text-slate-900">{pendingCase.caseCode}</span>
          </div>
          <div className="flex items-center justify-between gap-2 px-3.5 py-2">
            <span className="text-slate-500">Người khám</span>
            <span className="font-semibold text-slate-900">
              {pendingCase.patientFullName} · {PATIENT_GENDER_LABELS[pendingCase.gender]}
            </span>
          </div>
          <div className="flex items-center justify-between gap-2 px-3.5 py-2">
            <span className="text-slate-500">CCCD / Ngày sinh</span>
            <span className="font-mono text-slate-700 tabular-nums">
              {pendingCase.citizenId} · {formatDate(pendingCase.dateOfBirth)}
            </span>
          </div>
          <div className="flex items-center justify-between gap-2 px-3.5 py-2">
            <span className="text-slate-500">Loại / Gói khám</span>
            <span className="text-right font-medium text-slate-800">
              {pendingCase.servicePackageName ?? EXAM_PURPOSE_LABELS[pendingCase.purposeType]}
            </span>
          </div>
        </div>

        {/* Itemized Breakdown */}
        <div className="overflow-hidden rounded-md border border-[#E2E8F0] bg-white">
          <div className="border-b border-[#E2E8F0] bg-[#F8FAFC] px-3.5 py-2 text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            Bảng kê chi tiết hạng mục phải thu
          </div>

          {detailQuery.isLoading ? (
            <div className="p-4">
              <PageLoader message="Đang tải bảng kê chi tiết..." />
            </div>
          ) : (
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>Hạng mục</TableHead>
                  <TableHead>Phân loại</TableHead>
                  <TableHead className="text-right">Số tiền</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {pendingCase.packagePriceSnapshot > 0 && (
                  <TableRow>
                    <TableCell className="font-medium text-slate-900">
                      {pendingCase.servicePackageName ?? 'Gói khám sức khỏe'}
                    </TableCell>
                    <TableCell className="text-xs text-slate-500">Gói khám</TableCell>
                    <TableCell className="text-right font-mono font-medium text-slate-900 tabular-nums">
                      {formatCurrencyVnd(pendingCase.packagePriceSnapshot)}
                    </TableCell>
                  </TableRow>
                )}

                {extraStations.map((st) => (
                  <TableRow key={st.id}>
                    <TableCell>
                      <p className="font-medium text-slate-800">{st.specialtyName}</p>
                      <p className="font-mono text-[11px] text-slate-400">{st.specialtyCode}</p>
                    </TableCell>
                    <TableCell className="text-xs text-slate-500">Chuyên khoa thêm</TableCell>
                    <TableCell className="text-right font-mono text-slate-900 tabular-nums">
                      {formatCurrencyVnd(st.priceSnapshot)}
                    </TableCell>
                  </TableRow>
                ))}

                {extraDiagnostics.map((ord) => (
                  <TableRow key={ord.id}>
                    <TableCell>
                      <p className="font-medium text-slate-800">{ord.serviceNameSnapshot}</p>
                      <p className="font-mono text-[11px] text-slate-400">{ord.serviceCode}</p>
                    </TableCell>
                    <TableCell className="text-xs text-slate-500">CLS chọn thêm</TableCell>
                    <TableCell className="text-right font-mono text-slate-900 tabular-nums">
                      {formatCurrencyVnd(ord.priceSnapshot)}
                    </TableCell>
                  </TableRow>
                ))}

                <TableRow className="bg-[#FAFBFC] hover:bg-[#FAFBFC]">
                  <TableCell colSpan={2} className="font-semibold text-slate-900">
                    Tổng số tiền phải thu
                  </TableCell>
                  <TableCell className="text-right font-mono text-[15px] font-bold text-[#0F766E] tabular-nums">
                    {formatCurrencyVnd(pendingCase.totalAmount)}
                  </TableCell>
                </TableRow>
              </TableBody>
            </Table>
          )}
        </div>

        {/* Payment Method Form */}
        <form
          id="confirm-intake-payment-form"
          onSubmit={handleSubmit(onSubmit)}
          noValidate
          className="space-y-3.5"
        >
          <div className="space-y-1.5">
            <label className="block text-xs font-semibold text-slate-700">
              Phương thức thanh toán <span className="text-red-600">*</span>
            </label>
            <div className="grid grid-cols-2 gap-2.5">
              {INTAKE_PAYMENT_METHODS.map((method) => {
                const isSelected = selectedMethod === method
                return (
                  <button
                    key={method}
                    type="button"
                    onClick={() => setValue('paymentMethod', method, { shouldValidate: true })}
                    className={cn(
                      'rounded-md border px-3.5 py-2.5 text-left transition-colors',
                      isSelected
                        ? 'border-[#0F766E] bg-[#F0FDFA]'
                        : 'border-[#E2E8F0] bg-white hover:bg-slate-50',
                    )}
                  >
                    <p className="text-[13px] font-semibold text-slate-900">
                      {PAYMENT_METHOD_LABELS[method]}
                    </p>
                    <p className="font-mono text-[11px] text-slate-500">{method}</p>
                  </button>
                )
              })}
            </div>
            {errors.paymentMethod && (
              <p className="text-xs font-medium text-red-600">{errors.paymentMethod.message}</p>
            )}
          </div>

          <Input
            id="billing-cashier-note"
            label="Ghi chú biên lai / tham chiếu giao dịch (tùy chọn)"
            placeholder="VD: Đã nhận đủ tiền mặt / Mã GD ngân hàng #FT2612..."
            error={errors.cashierNote?.message}
            helperText="Ghi chú được hiển thị trên phiếu thu khi in trong phiên này."
            {...register('cashierNote')}
          />

          <Alert variant="info">
            Khi xác nhận, hệ thống sinh biên lai <strong>CONFIRMED</strong> và mở khóa hồ sơ từ{' '}
            <span className="font-mono">REGISTERED</span> →{' '}
            <span className="font-mono">IN_PROGRESS</span> để các trạm bắt đầu khám.
          </Alert>
        </form>
      </div>
    </Modal>
  )
}

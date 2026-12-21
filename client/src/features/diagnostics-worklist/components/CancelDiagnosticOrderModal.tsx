import { zodResolver } from '@hookform/resolvers/zod'
import { RefreshCw } from 'lucide-react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import {
  extractApiErrorMessage,
  isConcurrencyConflictError,
} from '../../../shared/api/problemDetails'
import { Alert, Button, Modal, useToast } from '../../../shared/components/ui'
import { useCancelDiagnosticOrderMutation } from '../hooks'
import {
  cancelDiagnosticOrderSchema,
  type CancelDiagnosticOrderFormValues,
} from '../schemas'

export function CancelDiagnosticOrderModal({
  isOpen,
  onClose,
  orderId,
  caseCode,
  serviceName,
  rowVersion,
  onCancelled,
  onConflictReload,
}: {
  isOpen: boolean
  onClose: () => void
  orderId: string
  caseCode: string
  serviceName: string
  rowVersion: number
  onCancelled: () => void
  onConflictReload?: () => Promise<void>
}) {
  const toast = useToast()
  const cancelMutation = useCancelDiagnosticOrderMutation()
  const [submitError, setSubmitError] = useState<string | null>(null)
  const [conflict, setConflict] = useState(false)

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<CancelDiagnosticOrderFormValues>({
    resolver: zodResolver(cancelDiagnosticOrderSchema),
    defaultValues: { cancelReason: '' },
  })

  const handleClose = () => {
    setSubmitError(null)
    setConflict(false)
    reset({ cancelReason: '' })
    onClose()
  }

  const onSubmit = async (values: CancelDiagnosticOrderFormValues) => {
    setSubmitError(null)
    setConflict(false)
    try {
      await cancelMutation.mutateAsync({
        orderId,
        payload: {
          cancelReason: values.cancelReason.trim(),
          rowVersion,
        },
      })
      toast.success(`Đã hủy phiếu CLS "${serviceName}" (${caseCode}).`)
      onCancelled()
      handleClose()
    } catch (err: unknown) {
      if (isConcurrencyConflictError(err)) {
        setConflict(true)
      }
      setSubmitError(extractApiErrorMessage(err, 'Không thể hủy phiếu cận lâm sàng.'))
    }
  }

  return (
    <Modal
      isOpen={isOpen}
      onClose={handleClose}
      size="md"
      title={`Hủy phiếu CLS — ${serviceName}`}
      description={`Hồ sơ ${caseCode} · Chỉ hủy được phiếu chưa trả kết quả (ORDERED).`}
      preventClose={cancelMutation.isPending}
      footer={
        <>
          <Button variant="outline" onClick={handleClose} disabled={cancelMutation.isPending}>
            Đóng
          </Button>
          <Button
            type="submit"
            form="cancel-diagnostic-order-form"
            variant="danger"
            isLoading={cancelMutation.isPending}
          >
            Xác nhận hủy phiếu
          </Button>
        </>
      }
    >
      <form
        id="cancel-diagnostic-order-form"
        onSubmit={handleSubmit(onSubmit)}
        noValidate
        className="space-y-3"
      >
        {conflict && (
          <Alert
            variant="warning"
            title="Xung đột dữ liệu đồng thời (409 Conflict)"
            action={
              onConflictReload && (
                <Button
                  variant="outline"
                  size="xs"
                  leftIcon={<RefreshCw className="h-3.5 w-3.5" />}
                  onClick={async () => {
                    await onConflictReload()
                    setConflict(false)
                    setSubmitError(null)
                  }}
                >
                  Tải lại dữ liệu mới nhất
                </Button>
              )
            }
          >
            Phiếu CLS đã được cập nhật trước đó. Vui lòng tải lại dữ liệu mới nhất.
          </Alert>
        )}

        {submitError && !conflict && (
          <Alert variant="error" title="Không thể hủy phiếu CLS">
            {submitError}
          </Alert>
        )}

        <div className="space-y-1">
          <label
            htmlFor="cancel-diag-reason"
            className="block text-xs font-semibold text-slate-700"
          >
            Lý do hủy phiếu CLS <span className="text-red-600">*</span>
          </label>
          <textarea
            id="cancel-diag-reason"
            rows={3}
            placeholder="Nhập tối thiểu 5 ký tự lý do hủy (VD: Bác sĩ hủy chỉ định trùng / Người khám từ chối thực hiện)..."
            className="w-full rounded-md border border-[#E2E8F0] bg-white px-3 py-2 text-[13px] text-slate-900 placeholder:text-slate-400 focus:border-[#0F766E] focus:ring-2 focus:ring-[#0F766E]/15 focus:outline-none"
            {...register('cancelReason')}
          />
          {errors.cancelReason && (
            <p className="text-xs font-medium text-red-600">{errors.cancelReason.message}</p>
          )}
        </div>
      </form>
    </Modal>
  )
}

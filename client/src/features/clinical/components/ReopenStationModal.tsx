import { zodResolver } from '@hookform/resolvers/zod'
import { RefreshCw } from 'lucide-react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import {
  extractApiErrorMessage,
  isConcurrencyConflictError,
} from '../../../shared/api/problemDetails'
import { Alert, Button, Modal, useToast } from '../../../shared/components/ui'
import { useReopenStationMutation } from '../hooks'
import { reopenStationSchema, type ReopenStationFormValues } from '../schemas'
import type { ClinicalStationDetailDto } from '../types'

export function ReopenStationModal({
  isOpen,
  onClose,
  station,
  onSuccess,
  onConflictReload,
}: {
  isOpen: boolean
  onClose: () => void
  station: ClinicalStationDetailDto
  onSuccess: (updated: ClinicalStationDetailDto) => void
  onConflictReload: () => Promise<void>
}) {
  const toast = useToast()
  const reopenMutation = useReopenStationMutation()
  const [submitError, setSubmitError] = useState<string | null>(null)
  const [conflict, setConflict] = useState(false)

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<ReopenStationFormValues>({
    resolver: zodResolver(reopenStationSchema),
    defaultValues: { reason: '' },
  })

  const handleClose = () => {
    setSubmitError(null)
    setConflict(false)
    reset({ reason: '' })
    onClose()
  }

  const onSubmit = async (values: ReopenStationFormValues) => {
    setSubmitError(null)
    setConflict(false)
    try {
      const updated = await reopenMutation.mutateAsync({
        caseId: station.examCaseId,
        stationId: station.stationId,
        payload: {
          reason: values.reason.trim(),
          rowVersion: station.rowVersion,
        },
      })
      toast.success(`Đã mở lại trạm "${station.specialtyName}" về trạng thái Đang khám.`)
      onSuccess(updated)
      handleClose()
    } catch (err: unknown) {
      if (isConcurrencyConflictError(err)) {
        setConflict(true)
      }
      setSubmitError(extractApiErrorMessage(err, 'Không thể mở lại trạm khám.'))
    }
  }

  return (
    <Modal
      isOpen={isOpen}
      onClose={handleClose}
      size="md"
      title={`Mở lại trạm khám — ${station.specialtyName}`}
      description={`Hồ sơ ${station.caseCode} · Chuyển trạm từ ${station.status} → IN_PROGRESS`}
      preventClose={reopenMutation.isPending}
      footer={
        <>
          <Button variant="outline" onClick={handleClose} disabled={reopenMutation.isPending}>
            Đóng
          </Button>
          <Button
            type="submit"
            form="reopen-station-form"
            variant="primary"
            isLoading={reopenMutation.isPending}
          >
            Xác nhận mở lại trạm
          </Button>
        </>
      }
    >
      <form
        id="reopen-station-form"
        onSubmit={handleSubmit(onSubmit)}
        noValidate
        className="space-y-3"
      >
        {conflict && (
          <Alert
            variant="warning"
            title="Xung đột dữ liệu đồng thời (409 Conflict)"
            action={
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
            }
          >
            Trạm khám đã được người dùng khác cập nhật. Vui lòng tải lại dữ liệu mới nhất.
          </Alert>
        )}

        {submitError && !conflict && (
          <Alert variant="error" title="Không thể mở lại trạm khám">
            {submitError}
          </Alert>
        )}

        <Alert variant="warning" title="Lưu ý về trạng thái hồ sơ">
          Mở lại trạm sẽ đưa trạm về trạng thái <span className="font-mono">IN_PROGRESS</span>.
          Nếu hồ sơ đang ở trạng thái <span className="font-mono">READY_FOR_CONCLUSION</span>, hệ
          thống sẽ <strong>tự động kéo lùi hồ sơ về IN_PROGRESS</strong> để bác sĩ cập nhật lại.
        </Alert>

        <div className="space-y-1">
          <label htmlFor="reopen-reason" className="block text-xs font-semibold text-slate-700">
            Lý do mở lại trạm <span className="text-red-600">*</span>
          </label>
          <textarea
            id="reopen-reason"
            rows={3}
            placeholder="Nhập tối thiểu 5 ký tự lý do mở lại trạm (VD: Cần đo lại thính lực / bổ sung ghi chú lâm sàng)..."
            className="w-full rounded-md border border-[#E2E8F0] bg-white px-3 py-2 text-[13px] text-slate-900 placeholder:text-slate-400 focus:border-[#0F766E] focus:ring-2 focus:ring-[#0F766E]/15 focus:outline-none"
            {...register('reason')}
          />
          {errors.reason && (
            <p className="text-xs font-medium text-red-600">{errors.reason.message}</p>
          )}
        </div>
      </form>
    </Modal>
  )
}

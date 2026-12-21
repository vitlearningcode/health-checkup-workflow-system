import { zodResolver } from '@hookform/resolvers/zod'
import { RefreshCw } from 'lucide-react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import {
  extractApiErrorMessage,
  isConcurrencyConflictError,
} from '../../../shared/api/problemDetails'
import { Alert, Button, Modal, useToast } from '../../../shared/components/ui'
import { useExemptStationMutation } from '../hooks'
import { exemptStationSchema, type ExemptStationFormValues } from '../schemas'
import type { ClinicalStationDetailDto } from '../types'

export function ExemptStationModal({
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
  const exemptMutation = useExemptStationMutation()
  const [submitError, setSubmitError] = useState<string | null>(null)
  const [conflict, setConflict] = useState(false)

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<ExemptStationFormValues>({
    resolver: zodResolver(exemptStationSchema),
    defaultValues: { exemptionReason: '' },
  })

  const hasSavedObs = station.parameters.some((p) => p.observationId !== null)

  const handleClose = () => {
    setSubmitError(null)
    setConflict(false)
    reset({ exemptionReason: '' })
    onClose()
  }

  const onSubmit = async (values: ExemptStationFormValues) => {
    setSubmitError(null)
    setConflict(false)
    try {
      const updated = await exemptMutation.mutateAsync({
        caseId: station.examCaseId,
        stationId: station.stationId,
        payload: {
          exemptionReason: values.exemptionReason.trim(),
          rowVersion: station.rowVersion,
        },
      })
      toast.success(`Đã đánh dấu miễn khám trạm "${station.specialtyName}".`)
      onSuccess(updated)
      handleClose()
    } catch (err: unknown) {
      if (isConcurrencyConflictError(err)) {
        setConflict(true)
      }
      setSubmitError(extractApiErrorMessage(err, 'Không thể đánh dấu miễn khám.'))
    }
  }

  return (
    <Modal
      isOpen={isOpen}
      onClose={handleClose}
      size="md"
      title={`Miễn khám — ${station.specialtyName}`}
      description={`Hồ sơ ${station.caseCode} · Ghi nhận vào nhật ký kiểm toán bất biến (audit log).`}
      preventClose={exemptMutation.isPending}
      footer={
        <>
          <Button variant="outline" onClick={handleClose} disabled={exemptMutation.isPending}>
            Đóng
          </Button>
          <Button
            type="submit"
            form="exempt-station-form"
            variant="amber"
            isLoading={exemptMutation.isPending}
          >
            Xác nhận miễn khám
          </Button>
        </>
      }
    >
      <form
        id="exempt-station-form"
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
          <Alert variant="error" title="Không thể miễn khám">
            {submitError}
          </Alert>
        )}

        {hasSavedObs && (
          <Alert variant="warning" title="Sẽ xóa dữ liệu nháp hiện có">
            Trạm khám đang có các chỉ số nháp đã lưu. Khi đánh dấu <strong>EXEMPTED</strong>, hệ
            thống sẽ xóa các chỉ số nháp này để đảm bảo ràng buộc toàn vẹn CSDL.
          </Alert>
        )}

        <div className="space-y-1">
          <label
            htmlFor="exempt-reason"
            className="block text-xs font-semibold text-slate-700"
          >
            Lý do miễn khám <span className="text-red-600">*</span>
          </label>
          <textarea
            id="exempt-reason"
            rows={3}
            placeholder="Nhập tối thiểu 5 ký tự lý do miễn khám (VD: Bệnh nhân chưa lập gia đình, xác nhận xin miễn khám phụ khoa)..."
            className="w-full rounded-md border border-[#E2E8F0] bg-white px-3 py-2 text-[13px] text-slate-900 placeholder:text-slate-400 focus:border-[#0F766E] focus:ring-2 focus:ring-[#0F766E]/15 focus:outline-none"
            {...register('exemptionReason')}
          />
          {errors.exemptionReason && (
            <p className="text-xs font-medium text-red-600">{errors.exemptionReason.message}</p>
          )}
        </div>
      </form>
    </Modal>
  )
}

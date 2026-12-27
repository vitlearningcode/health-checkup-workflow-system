import { zodResolver } from '@hookform/resolvers/zod'
import { RefreshCw } from 'lucide-react'
import { useMemo, useState } from 'react'
import { useForm } from 'react-hook-form'
import { useAuth } from '../../../app/useAuth'
import {
  extractApiErrorMessage,
  isConcurrencyConflictError,
} from '../../../shared/api/problemDetails'
import { Alert, Button, Modal, Select, useToast } from '../../../shared/components/ui'
import { getLicenseExpiryStatus } from '../../../shared/utils/format'
import { usePractitionersQuery } from '../../iam/hooks'
import { useOpenExamCaseAmendmentMutation } from '../hooks'
import { openAmendmentFormSchema, type OpenAmendmentFormValues } from '../schemas'
import type { ExamCaseConclusionReviewDto } from '../types'

export function OpenAmendmentModal({
  isOpen,
  onClose,
  review,
  onSuccess,
  onConflictReload,
}: {
  isOpen: boolean
  onClose: () => void
  review: ExamCaseConclusionReviewDto
  onSuccess: () => Promise<void>
  onConflictReload: () => Promise<void>
}) {
  const { isAdmin, practitioner } = useAuth()
  const toast = useToast()
  const amendMutation = useOpenExamCaseAmendmentMutation()

  const [submitError, setSubmitError] = useState<string | null>(null)
  const [conflictDetected, setConflictDetected] = useState(false)
  const [isReloading, setIsReloading] = useState(false)

  const needsAdminPractitionerPick = isAdmin && !practitioner
  const practitionersQuery = usePractitionersQuery(
    { activeOnly: true, canConcludeKsk: true },
    isOpen && needsAdminPractitionerPick,
  )

  const eligiblePractitioners = useMemo(() => {
    const list = practitionersQuery.data ?? []
    return list.filter((p) => {
      const expiry = getLicenseExpiryStatus(p.licenseExpiryDate)
      return p.isActive && p.canConcludeKsk && expiry.status !== 'expired'
    })
  }, [practitionersQuery.data])

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<OpenAmendmentFormValues>({
    resolver: zodResolver(openAmendmentFormSchema),
    defaultValues: {
      amendmentReason: '',
      practitionerId: '',
    },
  })

  const handleClose = () => {
    if (amendMutation.isPending) return
    setSubmitError(null)
    setConflictDetected(false)
    reset({ amendmentReason: '', practitionerId: '' })
    onClose()
  }

  const handleReload = async () => {
    setIsReloading(true)
    try {
      await onConflictReload()
      setConflictDetected(false)
      setSubmitError(null)
      toast.info('Đã tải lại dữ liệu hồ sơ mới nhất.')
    } finally {
      setIsReloading(false)
    }
  }

  const onSubmit = async (values: OpenAmendmentFormValues) => {
    setSubmitError(null)
    setConflictDetected(false)

    if (needsAdminPractitionerPick && !values.practitionerId) {
      setSubmitError('Vui lòng chọn bác sĩ có thẩm quyền mở đính chính hồ sơ.')
      return
    }

    try {
      await amendMutation.mutateAsync({
        caseId: review.examCaseId,
        payload: {
          amendmentReason: values.amendmentReason.trim(),
          rowVersion: review.rowVersion,
          practitionerId: needsAdminPractitionerPick ? values.practitionerId : null,
        },
      })
      toast.success(`Đã mở đính chính cho hồ sơ ${review.caseCode}.`)
      reset({ amendmentReason: '', practitionerId: '' })
      onClose()
      await onSuccess()
    } catch (err: unknown) {
      if (isConcurrencyConflictError(err)) {
        setConflictDetected(true)
      }
      setSubmitError(extractApiErrorMessage(err, 'Không thể mở đính chính hồ sơ.'))
    }
  }

  return (
    <Modal
      isOpen={isOpen}
      onClose={handleClose}
      size="md"
      title={`Mở đính chính hồ sơ ${review.caseCode}`}
      description="Thao tác sẽ được ghi nhận vào nhật ký kiểm soát không thể xóa sửa."
      preventClose={amendMutation.isPending}
      footer={
        <>
          <Button variant="outline" onClick={handleClose} disabled={amendMutation.isPending}>
            Hủy
          </Button>
          <Button
            type="submit"
            form="open-amendment-form"
            variant="primary"
            isLoading={amendMutation.isPending}
          >
            Xác nhận mở đính chính
          </Button>
        </>
      }
    >
      <form id="open-amendment-form" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-3.5">
        <Alert variant="info">
          Bản kết luận hiện tại sẽ được giữ nguyên trong lịch sử; sau khi chỉnh sửa hệ thống sẽ tạo
          bản đính chính mới.
        </Alert>

        {conflictDetected && (
          <Alert
            variant="warning"
            title="Hồ sơ vừa được cập nhật bởi người khác"
            action={
              <Button
                variant="outline"
                size="xs"
                isLoading={isReloading}
                leftIcon={<RefreshCw className="h-3.5 w-3.5" />}
                onClick={() => void handleReload()}
              >
                Tải lại hồ sơ mới nhất
              </Button>
            }
          >
            Vui lòng tải lại dữ liệu hồ sơ mới nhất trước khi mở đính chính.
          </Alert>
        )}

        {submitError && !conflictDetected && (
          <Alert variant="error" title="Không thể mở đính chính">
            {submitError}
          </Alert>
        )}

        {needsAdminPractitionerPick && (
          <Select
            id="amend-practitioner"
            label="Bác sĩ thực hiện mở đính chính"
            required
            options={[
              { value: '', label: '— Chọn bác sĩ có thẩm quyền ký KSK —' },
              ...eligiblePractitioners.map((p) => ({
                value: p.id,
                label: `${p.fullName} — ${p.licenseNumber}`,
              })),
            ]}
            error={errors.practitionerId?.message}
            {...register('practitionerId')}
          />
        )}

        <div className="space-y-1">
          <label htmlFor="amend-reason" className="block text-xs font-semibold text-slate-700">
            Lý do mở đính chính <span className="text-[#BE123C]">*</span>
          </label>
          <textarea
            id="amend-reason"
            rows={3}
            placeholder="Nhập tối thiểu 10 ký tự nêu rõ lý do cần đính chính hồ sơ..."
            className="w-full rounded-md border border-[#E2E8F0] bg-white px-3 py-2 text-[13px] text-slate-900 placeholder:text-slate-400 focus:border-[#0F766E] focus:ring-2 focus:ring-[#0F766E]/15 focus:outline-none"
            {...register('amendmentReason')}
          />
          {errors.amendmentReason && (
            <p className="text-xs font-medium text-[#BE123C]">{errors.amendmentReason.message}</p>
          )}
        </div>
      </form>
    </Modal>
  )
}

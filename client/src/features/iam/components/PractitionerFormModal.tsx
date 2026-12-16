import { zodResolver } from '@hookform/resolvers/zod'
import { useMemo, useState } from 'react'
import { useForm } from 'react-hook-form'
import { extractApiErrorMessage } from '../../../shared/api/problemDetails'
import {
  Alert,
  Button,
  Input,
  Modal,
  Select,
  useToast,
} from '../../../shared/components/ui'
import { getTodayIsoDate } from '../../../shared/utils/format'
import {
  useCreatePractitionerMutation,
  useUpdatePractitionerMutation,
  useUsersQuery,
} from '../hooks'
import {
  upsertPractitionerSchema,
  type UpsertPractitionerFormValues,
} from '../schemas'
import type { PractitionerDto } from '../types'

export interface PractitionerFormModalProps {
  isOpen: boolean
  onClose: () => void
  editingPractitioner: PractitionerDto | null
}

export function PractitionerFormModal({
  isOpen,
  onClose,
  editingPractitioner,
}: PractitionerFormModalProps) {
  if (!isOpen) {
    return null
  }

  return (
    <PractitionerFormModalInner
      key={editingPractitioner?.id ?? 'new-practitioner'}
      onClose={onClose}
      editingPractitioner={editingPractitioner}
    />
  )
}

function PractitionerFormModalInner({
  onClose,
  editingPractitioner,
}: {
  onClose: () => void
  editingPractitioner: PractitionerDto | null
}) {
  const toast = useToast()
  const usersQuery = useUsersQuery(undefined, true)
  const createMutation = useCreatePractitionerMutation()
  const updateMutation = useUpdatePractitionerMutation()
  const [submitError, setSubmitError] = useState<string | null>(null)

  const isEditing = Boolean(editingPractitioner)
  const isSubmitting = createMutation.isPending || updateMutation.isPending

  const initialValues = useMemo<UpsertPractitionerFormValues>(
    () =>
      editingPractitioner
        ? {
            userAccountId: editingPractitioner.userAccountId ?? '',
            practitionerCode: editingPractitioner.practitionerCode,
            fullName: editingPractitioner.fullName,
            professionalTitle: editingPractitioner.professionalTitle,
            licenseNumber: editingPractitioner.licenseNumber,
            licenseIssuedDate: editingPractitioner.licenseIssuedDate,
            licenseExpiryDate: editingPractitioner.licenseExpiryDate ?? '',
            canConcludeKsk: editingPractitioner.canConcludeKsk,
            signatureImageUrl: editingPractitioner.signatureImageUrl ?? '',
            isActive: editingPractitioner.isActive,
          }
        : {
            userAccountId: '',
            practitionerCode: '',
            fullName: '',
            professionalTitle: '',
            licenseNumber: '',
            licenseIssuedDate: getTodayIsoDate(),
            licenseExpiryDate: '',
            canConcludeKsk: false,
            signatureImageUrl: '',
            isActive: true,
          },
    [editingPractitioner],
  )

  const {
    register,
    handleSubmit,
    getValues,
    setValue,
    formState: { errors },
  } = useForm<UpsertPractitionerFormValues>({
    resolver: zodResolver(upsertPractitionerSchema),
    defaultValues: initialValues,
  })

  const handleUserAccountChange = (accountId: string) => {
    setValue('userAccountId', accountId, { shouldDirty: true })
    if (accountId && !getValues('fullName').trim()) {
      const matched = (usersQuery.data ?? []).find((u) => u.id === accountId)
      if (matched) {
        setValue('fullName', matched.fullName, { shouldValidate: true })
      }
    }
  }

  const onSubmit = async (values: UpsertPractitionerFormValues) => {
    setSubmitError(null)
    const payload = {
      userAccountId:
        values.userAccountId.trim() === '' ? null : values.userAccountId.trim(),
      practitionerCode: values.practitionerCode.trim(),
      fullName: values.fullName.trim(),
      professionalTitle: values.professionalTitle.trim(),
      licenseNumber: values.licenseNumber.trim(),
      licenseIssuedDate: values.licenseIssuedDate,
      licenseExpiryDate:
        values.licenseExpiryDate.trim() === '' ? null : values.licenseExpiryDate.trim(),
      canConcludeKsk: values.canConcludeKsk,
      signatureImageUrl:
        values.signatureImageUrl.trim() === '' ? null : values.signatureImageUrl.trim(),
      isActive: values.isActive,
    }

    try {
      if (editingPractitioner) {
        const updated = await updateMutation.mutateAsync({
          id: editingPractitioner.id,
          payload,
        })
        toast.success(`Đã cập nhật hồ sơ hành nghề "${updated.practitionerCode}".`)
      } else {
        const created = await createMutation.mutateAsync(payload)
        toast.success(`Đã tạo hồ sơ hành nghề "${created.practitionerCode}".`)
      }
      onClose()
    } catch (err: unknown) {
      setSubmitError(
        extractApiErrorMessage(err, 'Không thể lưu hồ sơ nhân sự hành nghề.'),
      )
    }
  }

  const userOptions = [
    { value: '', label: '— Chưa gắn tài khoản đăng nhập —' },
    ...(usersQuery.data ?? []).map((u) => {
      const occupiedByOther =
        Boolean(u.practitionerId) && u.practitionerId !== editingPractitioner?.id
      return {
        value: u.id,
        label: occupiedByOther
          ? `${u.username} — ${u.fullName} (Đã gắn ${u.practitionerCode ?? 'nhân sự khác'})`
          : `${u.username} — ${u.fullName}`,
        disabled: occupiedByOther,
      }
    }),
  ]

  const userAccountRegister = register('userAccountId')

  return (
    <Modal
      isOpen
      onClose={onClose}
      title={
        isEditing
          ? `Cập nhật hồ sơ hành nghề — ${editingPractitioner?.practitionerCode}`
          : 'Tạo hồ sơ nhân sự hành nghề (GPHN / CCHN)'
      }
      description="Quản lý thông tin pháp lý Giấy phép hành nghề và thẩm quyền ký kết luận KSK."
      size="lg"
      preventClose={isSubmitting}
      footer={
        <>
          <Button variant="outline" onClick={onClose} disabled={isSubmitting}>
            Hủy bỏ
          </Button>
          <Button
            type="submit"
            form="practitioner-form"
            variant="primary"
            isLoading={isSubmitting}
          >
            {isEditing ? 'Lưu thay đổi' : 'Tạo hồ sơ hành nghề'}
          </Button>
        </>
      }
    >
      <form
        id="practitioner-form"
        onSubmit={handleSubmit(onSubmit)}
        noValidate
        className="space-y-4"
      >
        {submitError && (
          <Alert variant="error" title="Không thể lưu hồ sơ">
            {submitError}
          </Alert>
        )}

        <Select
          id="prac-user"
          label="Liên kết tài khoản đăng nhập (userAccountId)"
          helperText="Mỗi tài khoản chỉ liên kết tối đa 1 hồ sơ hành nghề."
          options={userOptions}
          error={errors.userAccountId?.message}
          {...userAccountRegister}
          onChange={(e) => handleUserAccountChange(e.target.value)}
        />

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <Input
            id="prac-code"
            label="Mã nhân sự y tế"
            placeholder="Ví dụ: BS-005, DD-002"
            required
            error={errors.practitionerCode?.message}
            {...register('practitionerCode')}
          />

          <Input
            id="prac-fullname"
            label="Họ và tên hành nghề"
            placeholder="Ví dụ: Nguyễn Minh Tuấn"
            required
            error={errors.fullName?.message}
            {...register('fullName')}
          />

          <Input
            id="prac-title"
            label="Chức danh chuyên môn"
            placeholder="Ví dụ: Bác sĩ CKII Nội tổng hợp"
            required
            error={errors.professionalTitle?.message}
            {...register('professionalTitle')}
          />

          <Input
            id="prac-license"
            label="Số GPHN / CCHN"
            placeholder="Ví dụ: 001829/AG-GPHN"
            required
            error={errors.licenseNumber?.message}
            {...register('licenseNumber')}
          />

          <Input
            id="prac-issued"
            type="date"
            label="Ngày cấp GPHN"
            required
            error={errors.licenseIssuedDate?.message}
            {...register('licenseIssuedDate')}
          />

          <Input
            id="prac-expiry"
            type="date"
            label="Ngày hết hạn GPHN (để trống nếu vô thời hạn)"
            error={errors.licenseExpiryDate?.message}
            {...register('licenseExpiryDate')}
          />
        </div>

        <Input
          id="prac-sig"
          label="Đường dẫn ảnh chữ ký số / mẫu chữ ký (tùy chọn)"
          placeholder="Ví dụ: /signatures/bs-005.png"
          error={errors.signatureImageUrl?.message}
          {...register('signatureImageUrl')}
        />

        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          <label className="flex items-start gap-2.5 rounded-lg border border-teal-200 bg-teal-50/60 p-3 text-xs text-slate-800">
            <input
              type="checkbox"
              className="mt-0.5 h-4 w-4 rounded border-slate-300 text-teal-700 focus:ring-teal-600"
              {...register('canConcludeKsk')}
            />
            <div>
              <p className="font-semibold text-teal-950">Được phép ký Kết luận KSK</p>
              <p className="mt-0.5 text-[11px] text-slate-600">
                Đủ điều kiện pháp lý theo TT 32/2023 &amp; TT 25/2026 để ký mục Kết luận Giấy KSK.
              </p>
            </div>
          </label>

          <label className="flex items-start gap-2.5 rounded-lg border border-slate-200 bg-slate-50 p-3 text-xs text-slate-800">
            <input
              type="checkbox"
              className="mt-0.5 h-4 w-4 rounded border-slate-300 text-teal-700 focus:ring-teal-600"
              {...register('isActive')}
            />
            <div>
              <p className="font-semibold text-slate-900">Đang hoạt động</p>
              <p className="mt-0.5 text-[11px] text-slate-600">
                Tắt trạng thái này sẽ tạm dừng quyền khám &amp; ký số của nhân sự.
              </p>
            </div>
          </label>
        </div>
      </form>
    </Modal>
  )
}

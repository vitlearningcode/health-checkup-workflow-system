import { zodResolver } from '@hookform/resolvers/zod'
import { useMemo, useState } from 'react'
import { useForm } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { extractApiErrorMessage } from '../../../shared/api/problemDetails'
import {
  Alert,
  Button,
  Input,
  Modal,
  Select,
  useToast,
} from '../../../shared/components/ui'
import {
  APPLICABLE_GENDERS,
  APPLICABLE_GENDER_LABELS,
  EXAM_PURPOSE_LABELS,
  EXAM_PURPOSE_TYPES,
  TEMPLATE_STATUS_LABELS,
} from '../../../shared/constants/domain'
import {
  useCreateServicePackageMutation,
  useTemplatesQuery,
  useUpdateServicePackageMutation,
} from '../hooks'
import {
  upsertServicePackageSchema,
  type UpsertServicePackageFormValues,
} from '../schemas'
import type { ServicePackageDto } from '../types'

export interface ServicePackageFormModalProps {
  isOpen: boolean
  onClose: () => void
  editingPackage: ServicePackageDto | null
}

export function ServicePackageFormModal({
  isOpen,
  onClose,
  editingPackage,
}: ServicePackageFormModalProps) {
  if (!isOpen) {
    return null
  }

  return (
    <ServicePackageFormModalInner
      key={editingPackage?.id ?? 'new-service-package'}
      onClose={onClose}
      editingPackage={editingPackage}
    />
  )
}

function ServicePackageFormModalInner({
  onClose,
  editingPackage,
}: {
  onClose: () => void
  editingPackage: ServicePackageDto | null
}) {
  const toast = useToast()
  const navigate = useNavigate()
  const templatesQuery = useTemplatesQuery()
  const createMutation = useCreateServicePackageMutation()
  const updateMutation = useUpdateServicePackageMutation(editingPackage?.id ?? '')
  const [submitError, setSubmitError] = useState<string | null>(null)

  const isEditing = Boolean(editingPackage)
  const isSubmitting = createMutation.isPending || updateMutation.isPending

  const templates = templatesQuery.data ?? []
  const defaultTemplateId = useMemo(() => {
    const list = templatesQuery.data ?? []
    const activeTpl = list.find((t) => t.status === 'ACTIVE')
    return activeTpl?.id ?? list[0]?.id ?? ''
  }, [templatesQuery.data])

  const initialValues = useMemo<UpsertServicePackageFormValues>(
    () =>
      editingPackage
        ? {
            packageCode: editingPackage.packageCode,
            packageName: editingPackage.packageName,
            templateVersionId: editingPackage.templateVersionId,
            purposeType: editingPackage.purposeType,
            applicableGender: editingPackage.applicableGender,
            basePrice: editingPackage.basePrice,
            isActive: editingPackage.isActive,
          }
        : {
            packageCode: '',
            packageName: '',
            templateVersionId: defaultTemplateId,
            purposeType: 'PERIODIC',
            applicableGender: 'ALL',
            basePrice: 450000,
            isActive: true,
          },
    [editingPackage, defaultTemplateId],
  )

  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<UpsertServicePackageFormValues>({
    resolver: zodResolver(upsertServicePackageSchema),
    values: initialValues,
  })

  const onSubmit = async (values: UpsertServicePackageFormValues) => {
    setSubmitError(null)
    const payload = {
      packageCode: values.packageCode.trim().toUpperCase(),
      packageName: values.packageName.trim(),
      templateVersionId: values.templateVersionId,
      purposeType: values.purposeType,
      applicableGender: values.applicableGender,
      basePrice: values.basePrice,
      isActive: values.isActive,
    }

    try {
      if (editingPackage) {
        const updated = await updateMutation.mutateAsync(payload)
        toast.success(`Đã cập nhật thông tin gói khám "${updated.packageName}".`)
        onClose()
      } else {
        const created = await createMutation.mutateAsync(payload)
        toast.success(
          `Đã tạo gói khám "${created.packageName}". Vui lòng cấu hình các hạng mục trong gói.`,
        )
        onClose()
        navigate(`/catalog/service-packages/${created.id}`)
      }
    } catch (err: unknown) {
      setSubmitError(extractApiErrorMessage(err, 'Không thể lưu gói khám dịch vụ.'))
    }
  }

  return (
    <Modal
      isOpen
      onClose={onClose}
      title={
        isEditing
          ? `Sửa thông tin gói khám — ${editingPackage?.packageCode}`
          : 'Tạo gói khám dịch vụ mới'
      }
      description="Thiết lập gói khám trọn gói gắn với phiên bản biểu mẫu KSK tương ứng."
      size="lg"
      preventClose={isSubmitting}
      footer={
        <>
          <Button variant="outline" onClick={onClose} disabled={isSubmitting}>
            Hủy bỏ
          </Button>
          <Button
            type="submit"
            form="service-package-form"
            variant="primary"
            isLoading={isSubmitting}
          >
            {isEditing ? 'Lưu cập nhật' : 'Tạo gói khám'}
          </Button>
        </>
      }
    >
      <form
        id="service-package-form"
        onSubmit={handleSubmit(onSubmit)}
        noValidate
        className="space-y-4"
      >
        {submitError && (
          <Alert variant="error" title="Không thể lưu gói khám">
            {submitError}
          </Alert>
        )}

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <Input
            id="pkg-code"
            label="Mã gói khám"
            placeholder="VD: PKG_PER_BASIC_M"
            required
            error={errors.packageCode?.message}
            {...register('packageCode')}
          />

          <Select
            id="pkg-purpose"
            label="Mục đích khám sức khỏe"
            required
            options={EXAM_PURPOSE_TYPES.map((p) => ({
              value: p,
              label: EXAM_PURPOSE_LABELS[p],
            }))}
            error={errors.purposeType?.message}
            {...register('purposeType')}
          />
        </div>

        <Input
          id="pkg-name"
          label="Tên gói khám dịch vụ"
          placeholder="VD: Gói KSK Định kỳ Cơ bản — Nam"
          required
          error={errors.packageName?.message}
          {...register('packageName')}
        />

        <Select
          id="pkg-template"
          label="Phiên bản biểu mẫu áp dụng"
          required
          options={[
            { value: '', label: '— Chọn phiên bản biểu mẫu —' },
            ...templates.map((t) => ({
              value: t.id,
              label: `${t.formCode} v${t.versionNo} — ${TEMPLATE_STATUS_LABELS[t.status]}`,
            })),
          ]}
          error={errors.templateVersionId?.message}
          {...register('templateVersionId')}
        />

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <Select
            id="pkg-gender"
            label="Giới tính áp dụng"
            required
            options={APPLICABLE_GENDERS.map((g) => ({
              value: g,
              label: APPLICABLE_GENDER_LABELS[g],
            }))}
            error={errors.applicableGender?.message}
            {...register('applicableGender')}
          />

          <Input
            id="pkg-price"
            type="number"
            min={0}
            step={1000}
            label="Giá trọn gói niêm yết (VND)"
            required
            error={errors.basePrice?.message}
            {...register('basePrice', { valueAsNumber: true })}
          />
        </div>

        <label className="flex items-center gap-2.5 rounded-lg border border-slate-200 bg-slate-50 px-3.5 py-2.5 text-xs font-medium text-slate-800">
          <input
            type="checkbox"
            className="h-4 w-4 rounded border-slate-300 text-teal-700 focus:ring-teal-600"
            {...register('isActive')}
          />
          <span>Đang mở bán / cho phép tiếp đón đăng ký gói khám này</span>
        </label>
      </form>
    </Modal>
  )
}

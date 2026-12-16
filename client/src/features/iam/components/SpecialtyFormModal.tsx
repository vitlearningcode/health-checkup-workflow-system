import { zodResolver } from '@hookform/resolvers/zod'
import { useMemo, useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { extractApiErrorMessage } from '../../../shared/api/problemDetails'
import {
  Alert,
  Button,
  Input,
  Modal,
  Select,
  useToast,
} from '../../../shared/components/ui'
import { useCreateSpecialtyMutation, useUpdateSpecialtyMutation } from '../hooks'
import {
  upsertSpecialtySchema,
  type UpsertSpecialtyFormValues,
} from '../schemas'
import type { SpecialtyDto } from '../types'

export interface SpecialtyFormModalProps {
  isOpen: boolean
  onClose: () => void
  editingSpecialty: SpecialtyDto | null
  defaultParentId?: string | null
  parentCandidates: readonly SpecialtyDto[]
}

export function SpecialtyFormModal({
  isOpen,
  onClose,
  editingSpecialty,
  defaultParentId = null,
  parentCandidates,
}: SpecialtyFormModalProps) {
  if (!isOpen) {
    return null
  }

  return (
    <SpecialtyFormModalInner
      key={editingSpecialty?.id ?? `new-specialty-${defaultParentId ?? 'root'}`}
      onClose={onClose}
      editingSpecialty={editingSpecialty}
      defaultParentId={defaultParentId}
      parentCandidates={parentCandidates}
    />
  )
}

function SpecialtyFormModalInner({
  onClose,
  editingSpecialty,
  defaultParentId,
  parentCandidates,
}: {
  onClose: () => void
  editingSpecialty: SpecialtyDto | null
  defaultParentId: string | null
  parentCandidates: readonly SpecialtyDto[]
}) {
  const toast = useToast()
  const createMutation = useCreateSpecialtyMutation()
  const updateMutation = useUpdateSpecialtyMutation()
  const [submitError, setSubmitError] = useState<string | null>(null)

  const isEditing = Boolean(editingSpecialty)
  const isSubmitting = createMutation.isPending || updateMutation.isPending

  const initialValues = useMemo<UpsertSpecialtyFormValues>(
    () =>
      editingSpecialty
        ? {
            parentSpecialtyId: editingSpecialty.parentSpecialtyId ?? '',
            code: editingSpecialty.code,
            name: editingSpecialty.name,
            isLeaf: editingSpecialty.isLeaf,
            defaultPrice: editingSpecialty.defaultPrice,
            displayOrder: editingSpecialty.displayOrder,
            isActive: editingSpecialty.isActive,
          }
        : {
            parentSpecialtyId: defaultParentId ?? '',
            code: '',
            name: '',
            isLeaf: true,
            defaultPrice: 50000,
            displayOrder: 1,
            isActive: true,
          },
    [editingSpecialty, defaultParentId],
  )

  const {
    register,
    handleSubmit,
    setValue,
    control,
    formState: { errors },
  } = useForm<UpsertSpecialtyFormValues>({
    resolver: zodResolver(upsertSpecialtySchema),
    defaultValues: initialValues,
  })

  const parentSpecialtyId = useWatch({ control, name: 'parentSpecialtyId' })
  const isLeaf = useWatch({ control, name: 'isLeaf' })

  const handleParentChange = (nextParentId: string) => {
    setValue('parentSpecialtyId', nextParentId, {
      shouldValidate: true,
      shouldDirty: true,
    })
    if (nextParentId !== '') {
      setValue('isLeaf', true, { shouldValidate: true })
    }
  }

  const handleIsLeafChange = (checked: boolean) => {
    setValue('isLeaf', checked, { shouldValidate: true, shouldDirty: true })
    if (!checked) {
      setValue('defaultPrice', 0, { shouldValidate: true })
    }
  }

  const onSubmit = async (values: UpsertSpecialtyFormValues) => {
    setSubmitError(null)
    const payload = {
      parentSpecialtyId:
        values.parentSpecialtyId.trim() === ''
          ? null
          : values.parentSpecialtyId.trim(),
      code: values.code.trim().toUpperCase(),
      name: values.name.trim(),
      isLeaf: values.isLeaf,
      defaultPrice: values.isLeaf ? values.defaultPrice : 0,
      displayOrder: values.displayOrder,
      isActive: values.isActive,
    }

    try {
      if (editingSpecialty) {
        const updated = await updateMutation.mutateAsync({
          id: editingSpecialty.id,
          payload,
        })
        toast.success(`Đã cập nhật chuyên khoa "${updated.name}".`)
      } else {
        const created = await createMutation.mutateAsync(payload)
        toast.success(`Đã tạo chuyên khoa "${created.name}".`)
      }
      onClose()
    } catch (err: unknown) {
      setSubmitError(
        extractApiErrorMessage(err, 'Không thể lưu thông tin chuyên khoa.'),
      )
    }
  }

  const parentSelectRegister = register('parentSpecialtyId')
  const isLeafRegister = register('isLeaf')

  const filteredParents = parentCandidates.filter(
    (p) => p.id !== editingSpecialty?.id,
  )

  return (
    <Modal
      isOpen
      onClose={onClose}
      title={
        isEditing
          ? `Chỉnh sửa chuyên khoa — ${editingSpecialty?.name}`
          : 'Thêm chuyên khoa mới (Cấu trúc 2 tầng)'
      }
      description="Hỗ trợ nhóm khoa cha (VD: Nội khoa) và chuyên khoa lá trực tiếp thực hiện khám lâm sàng."
      size="md"
      preventClose={isSubmitting}
      footer={
        <>
          <Button variant="outline" onClick={onClose} disabled={isSubmitting}>
            Hủy bỏ
          </Button>
          <Button
            type="submit"
            form="specialty-form"
            variant="primary"
            isLoading={isSubmitting}
          >
            {isEditing ? 'Lưu cập nhật' : 'Tạo chuyên khoa'}
          </Button>
        </>
      }
    >
      <form
        id="specialty-form"
        onSubmit={handleSubmit(onSubmit)}
        noValidate
        className="space-y-4"
      >
        {submitError && (
          <Alert variant="error" title="Không thể lưu chuyên khoa">
            {submitError}
          </Alert>
        )}

        <Select
          id="spec-parent"
          label="Thuộc nhóm chuyên khoa cha (Tầng 1)"
          helperText="Để trống nếu là chuyên khoa độc lập hoặc nhóm khoa cha cấp 1."
          error={errors.parentSpecialtyId?.message}
          {...parentSelectRegister}
          onChange={(e) => handleParentChange(e.target.value)}
        >
          <option value="">— Cấp 1 (Chuyên khoa độc lập / Nhóm khoa cha) —</option>
          {filteredParents.map((parent) => (
            <option key={parent.id} value={parent.id}>
              {parent.name} ({parent.code})
            </option>
          ))}
        </Select>

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <Input
            id="spec-code"
            label="Mã chuyên khoa"
            placeholder="VD: NOI_TUAN_HOAN, MAT"
            required
            error={errors.code?.message}
            {...register('code')}
          />

          <Input
            id="spec-order"
            type="number"
            min={1}
            step={1}
            label="Thứ tự hiển thị"
            required
            error={errors.displayOrder?.message}
            {...register('displayOrder', { valueAsNumber: true })}
          />
        </div>

        <Input
          id="spec-name"
          label="Tên hiển thị chuyên khoa"
          placeholder="VD: a. Tuần hoàn, Mắt, Tai - Mũi - Họng"
          required
          error={errors.name?.message}
          {...register('name')}
        />

        <Input
          id="spec-price"
          type="number"
          min={0}
          step={1000}
          label="Đơn giá khám lẻ mặc định (VND)"
          disabled={!isLeaf}
          helperText={
            isLeaf
              ? 'Áp dụng khi đăng ký khám lẻ hoặc làm giá tham chiếu trong gói khám.'
              : 'Nhóm chuyên khoa cha không thực hiện khám lẻ nên đơn giá cố định = 0 đ.'
          }
          error={errors.defaultPrice?.message}
          {...register('defaultPrice', { valueAsNumber: true })}
        />

        <div className="space-y-2.5">
          <label className="flex items-start gap-2.5 rounded-lg border border-slate-200 bg-slate-50 p-3 text-xs text-slate-800">
            <input
              type="checkbox"
              disabled={parentSpecialtyId !== ''}
              className="mt-0.5 h-4 w-4 rounded border-slate-300 text-teal-700 focus:ring-teal-600 disabled:opacity-50"
              {...isLeafRegister}
              onChange={(e) => handleIsLeafChange(e.target.checked)}
            />
            <div>
              <p className="font-semibold text-slate-900">
                Là chuyên khoa lá trực tiếp khám lâm sàng (isLeaf)
              </p>
              <p className="mt-0.5 text-[11px] text-slate-600">
                {parentSpecialtyId !== ''
                  ? 'Chuyên khoa thuộc nhóm cha bắt buộc phải là chuyên khoa lá (tối đa 2 tầng).'
                  : 'Bỏ chọn nếu đây là nhóm chuyên khoa cha dùng để gom các mục con (như Nội khoa).'}
              </p>
            </div>
          </label>
          {errors.isLeaf?.message && (
            <p className="text-xs font-medium text-rose-600">{errors.isLeaf.message}</p>
          )}

          <label className="flex items-center gap-2.5 rounded-lg border border-slate-200 bg-slate-50 px-3 py-2.5 text-xs font-medium text-slate-800">
            <input
              type="checkbox"
              className="h-4 w-4 rounded border-slate-300 text-teal-700 focus:ring-teal-600"
              {...register('isActive')}
            />
            <span>Đang áp dụng trong danh mục khám sức khỏe</span>
          </label>
        </div>
      </form>
    </Modal>
  )
}

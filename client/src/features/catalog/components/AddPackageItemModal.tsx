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
import {
  APPLICABLE_GENDERS,
  APPLICABLE_GENDER_LABELS,
  SERVICE_PACKAGE_ITEM_TYPES,
  SERVICE_PACKAGE_ITEM_TYPE_LABELS,
  type ServicePackageItemType,
} from '../../../shared/constants/domain'
import { formatCurrencyVnd } from '../../../shared/utils/format'
import { useDiagnosticServicesQuery } from '../../diagnostics/hooks'
import { useSpecialtiesQuery } from '../../iam/hooks'
import { useAddServicePackageItemMutation } from '../hooks'
import {
  addServicePackageItemSchema,
  toNullableNumber,
  type AddServicePackageItemFormValues,
} from '../schemas'
import type { ServicePackageItemDto } from '../types'

export interface AddPackageItemModalProps {
  isOpen: boolean
  onClose: () => void
  packageId: string
  defaultItemType: ServicePackageItemType
  existingItems: readonly ServicePackageItemDto[]
}

export function AddPackageItemModal({
  isOpen,
  onClose,
  packageId,
  defaultItemType,
  existingItems,
}: AddPackageItemModalProps) {
  if (!isOpen) {
    return null
  }

  return (
    <AddPackageItemModalInner
      key={`${packageId}-${defaultItemType}`}
      onClose={onClose}
      packageId={packageId}
      defaultItemType={defaultItemType}
      existingItems={existingItems}
    />
  )
}

function AddPackageItemModalInner({
  onClose,
  packageId,
  defaultItemType,
  existingItems,
}: {
  onClose: () => void
  packageId: string
  defaultItemType: ServicePackageItemType
  existingItems: readonly ServicePackageItemDto[]
}) {
  const toast = useToast()
  const addItemMutation = useAddServicePackageItemMutation(packageId)
  const leafSpecialtiesQuery = useSpecialtiesQuery({ onlyLeaf: true, activeOnly: true })
  const diagnosticServicesQuery = useDiagnosticServicesQuery({ activeOnly: true })

  const [submitError, setSubmitError] = useState<string | null>(null)

  const {
    register,
    handleSubmit,
    setValue,
    control,
    formState: { errors },
  } = useForm<AddServicePackageItemFormValues>({
    resolver: zodResolver(addServicePackageItemSchema),
    defaultValues: {
      itemType: defaultItemType,
      targetId: '',
      isRequired: true,
      allowExemption: false,
      applicableGender: 'ALL',
      itemPriceSnapshot: '',
    },
  })

  const itemType = useWatch({ control, name: 'itemType' })
  const targetId = useWatch({ control, name: 'targetId' })

  const existingSpecialtyIds = useMemo(
    () =>
      new Set(
        existingItems
          .filter((i) => i.specialtyId !== null)
          .map((i) => i.specialtyId as string),
      ),
    [existingItems],
  )

  const existingDiagnosticIds = useMemo(
    () =>
      new Set(
        existingItems
          .filter((i) => i.diagnosticServiceId !== null)
          .map((i) => i.diagnosticServiceId as string),
      ),
    [existingItems],
  )

  const suggestedRetailPrice = useMemo(() => {
    if (!targetId) {
      return null
    }
    if (itemType === 'CLINICAL_SPECIALTY') {
      return (
        (leafSpecialtiesQuery.data ?? []).find((s) => s.id === targetId)?.defaultPrice ??
        null
      )
    }
    return (
      (diagnosticServicesQuery.data ?? []).find((d) => d.id === targetId)
        ?.defaultPrice ?? null
    )
  }, [itemType, targetId, leafSpecialtiesQuery.data, diagnosticServicesQuery.data])

  const handleItemTypeChange = (nextType: ServicePackageItemType) => {
    setValue('itemType', nextType, { shouldValidate: true })
    setValue('targetId', '', { shouldValidate: false })
    setValue('itemPriceSnapshot', '', { shouldValidate: false })
  }

  const handleTargetChange = (nextTargetId: string) => {
    setValue('targetId', nextTargetId, { shouldValidate: true, shouldDirty: true })
    if (!nextTargetId) {
      setValue('itemPriceSnapshot', '')
      return
    }

    if (itemType === 'CLINICAL_SPECIALTY') {
      const spec = (leafSpecialtiesQuery.data ?? []).find((s) => s.id === nextTargetId)
      if (spec) {
        setValue('itemPriceSnapshot', String(spec.defaultPrice), {
          shouldValidate: true,
        })
        if (spec.code === 'SAN_PK') {
          setValue('applicableGender', 'FEMALE')
          setValue('allowExemption', true)
        }
      }
    } else {
      const diag = (diagnosticServicesQuery.data ?? []).find(
        (d) => d.id === nextTargetId,
      )
      if (diag) {
        setValue('itemPriceSnapshot', String(diag.defaultPrice), {
          shouldValidate: true,
        })
      }
    }
  }

  const onSubmit = async (values: AddServicePackageItemFormValues) => {
    setSubmitError(null)
    const isClinical = values.itemType === 'CLINICAL_SPECIALTY'

    try {
      const created = await addItemMutation.mutateAsync({
        itemType: values.itemType,
        specialtyId: isClinical ? values.targetId : null,
        diagnosticServiceId: isClinical ? null : values.targetId,
        isRequired: values.isRequired,
        allowExemption: values.allowExemption,
        applicableGender: values.applicableGender,
        itemPriceSnapshot: toNullableNumber(values.itemPriceSnapshot),
      })
      toast.success(
        `Đã thêm "${created.itemName ?? created.itemCode ?? 'hạng mục'}" vào gói khám.`,
      )
      onClose()
    } catch (err: unknown) {
      setSubmitError(
        extractApiErrorMessage(err, 'Không thể thêm hạng mục vào gói khám.'),
      )
    }
  }

  const itemTypeRegister = register('itemType')
  const targetRegister = register('targetId')

  const targetOptions =
    itemType === 'CLINICAL_SPECIALTY'
      ? [
          { value: '', label: '— Chọn chuyên khoa lá —' },
          ...(leafSpecialtiesQuery.data ?? []).map((s) => {
            const added = existingSpecialtyIds.has(s.id)
            return {
              value: s.id,
              label: `${s.name} (${s.code}) — Giá lẻ: ${formatCurrencyVnd(s.defaultPrice)}${added ? ' [Đã có trong gói]' : ''}`,
              disabled: added,
            }
          }),
        ]
      : [
          { value: '', label: '— Chọn dịch vụ Cận lâm sàng —' },
          ...(diagnosticServicesQuery.data ?? []).map((d) => {
            const added = existingDiagnosticIds.has(d.id)
            return {
              value: d.id,
              label: `${d.serviceName} (${d.serviceCode}) — Giá lẻ: ${formatCurrencyVnd(d.defaultPrice)}${added ? ' [Đã có trong gói]' : ''}`,
              disabled: added,
            }
          }),
        ]

  return (
    <Modal
      isOpen
      onClose={onClose}
      title="Thêm hạng mục vào Gói khám dịch vụ"
      description="Tự động gợi ý đơn giá lẻ hiện hành để tính tổng giá trị đối chiếu (totalRetailPrice)."
      size="md"
      preventClose={addItemMutation.isPending}
      footer={
        <>
          <Button
            variant="outline"
            onClick={onClose}
            disabled={addItemMutation.isPending}
          >
            Hủy bỏ
          </Button>
          <Button
            type="submit"
            form="add-package-item-form"
            variant="primary"
            isLoading={addItemMutation.isPending}
          >
            Thêm vào gói
          </Button>
        </>
      }
    >
      <form
        id="add-package-item-form"
        onSubmit={handleSubmit(onSubmit)}
        noValidate
        className="space-y-4"
      >
        {submitError && (
          <Alert variant="error" title="Không thể thêm hạng mục">
            {submitError}
          </Alert>
        )}

        <Select
          id="pkg-item-type"
          label="Nhóm hạng mục cấu thành"
          required
          options={SERVICE_PACKAGE_ITEM_TYPES.map((t) => ({
            value: t,
            label: SERVICE_PACKAGE_ITEM_TYPE_LABELS[t],
          }))}
          error={errors.itemType?.message}
          {...itemTypeRegister}
          onChange={(e) =>
            handleItemTypeChange(e.target.value as ServicePackageItemType)
          }
        />

        <Select
          id="pkg-item-target"
          label={
            itemType === 'CLINICAL_SPECIALTY'
              ? 'Chuyên khoa lá đang hoạt động'
              : 'Dịch vụ Cận lâm sàng đang hoạt động'
          }
          required
          options={targetOptions}
          error={errors.targetId?.message}
          {...targetRegister}
          onChange={(e) => handleTargetChange(e.target.value)}
        />

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <Select
            id="pkg-item-gender"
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
            id="pkg-item-price"
            type="number"
            min={0}
            step={1000}
            label="Đơn giá lẻ chụp trong gói (VND)"
            placeholder="Để trống sẽ tự chụp giá lẻ hiện hành"
            helperText={
              suggestedRetailPrice !== null
                ? `Giá lẻ danh mục hiện tại: ${formatCurrencyVnd(suggestedRetailPrice)}`
                : undefined
            }
            error={errors.itemPriceSnapshot?.message}
            {...register('itemPriceSnapshot')}
          />
        </div>

        <div className="space-y-2.5">
          <label className="flex items-start gap-2.5 rounded-lg border border-slate-200 bg-slate-50 p-3 text-xs text-slate-800">
            <input
              type="checkbox"
              className="mt-0.5 h-4 w-4 rounded border-slate-300 text-teal-700 focus:ring-teal-600"
              {...register('isRequired')}
            />
            <div>
              <p className="font-semibold text-slate-900">Hạng mục bắt buộc trong gói</p>
              <p className="mt-0.5 text-[11px] text-slate-600">
                Tự động sinh bàn khám chuyên khoa hoặc phiếu chỉ định CLS ngay khi tiếp đón.
              </p>
            </div>
          </label>

          <label className="flex items-start gap-2.5 rounded-lg border border-slate-200 bg-slate-50 p-3 text-xs text-slate-800">
            <input
              type="checkbox"
              className="mt-0.5 h-4 w-4 rounded border-slate-300 text-teal-700 focus:ring-teal-600"
              {...register('allowExemption')}
            />
            <div>
              <p className="font-semibold text-slate-900">
                Cho phép miễn khám có lý do (allowExemption)
              </p>
              <p className="mt-0.5 text-[11px] text-slate-600">
                Ví dụ: Miễn khám Sản phụ khoa hoặc X-quang ngực đối với phụ nữ đang mang thai.
              </p>
            </div>
          </label>
        </div>
      </form>
    </Modal>
  )
}

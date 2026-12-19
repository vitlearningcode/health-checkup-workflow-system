import { zodResolver } from '@hookform/resolvers/zod'
import { useMemo, useState } from 'react'
import { useForm } from 'react-hook-form'
import { extractApiErrorMessage } from '../../../shared/api/problemDetails'
import { Alert, Button, Input, Modal, Select, useToast } from '../../../shared/components/ui'
import {
  APPLICABLE_GENDER_LABELS,
  CORPORATE_CONTRACT_STATUSES,
  CORPORATE_CONTRACT_STATUS_LABELS,
} from '../../../shared/constants/domain'
import { formatCurrencyVnd, getTodayIsoDate } from '../../../shared/utils/format'
import { useServicePackagesQuery } from '../../catalog/hooks'
import {
  useCreateCorporateContractMutation,
  useUpdateCorporateContractMutation,
} from '../hooks'
import {
  upsertCorporateContractSchema,
  type UpsertCorporateContractFormValues,
} from '../schemas'
import type { CorporateContractDto, UpsertCorporateContractRequest } from '../types'

export interface CorporateContractFormModalProps {
  isOpen: boolean
  onClose: () => void
  editingContract: CorporateContractDto | null
  onSaved?: (contract: CorporateContractDto) => void
}

export function CorporateContractFormModal({
  isOpen,
  onClose,
  editingContract,
  onSaved,
}: CorporateContractFormModalProps) {
  if (!isOpen) {
    return null
  }

  return (
    <CorporateContractFormModalInner
      key={editingContract?.id ?? 'new-corporate-contract'}
      onClose={onClose}
      editingContract={editingContract}
      onSaved={onSaved}
    />
  )
}

function CorporateContractFormModalInner({
  onClose,
  editingContract,
  onSaved,
}: {
  onClose: () => void
  editingContract: CorporateContractDto | null
  onSaved?: (contract: CorporateContractDto) => void
}) {
  const toast = useToast()
  const packagesQuery = useServicePackagesQuery({ activeOnly: true })
  const createMutation = useCreateCorporateContractMutation()
  const updateMutation = useUpdateCorporateContractMutation()
  const [submitError, setSubmitError] = useState<string | null>(null)

  const isEditing = Boolean(editingContract)
  const isSubmitting = createMutation.isPending || updateMutation.isPending

  // Only allow active packages compatible with corporate contracts (exclude ON_DEMAND & PSYCHIATRIC)
  const eligiblePackages = useMemo(() => {
    const all = packagesQuery.data ?? []
    return all.filter((p) => p.purposeType !== 'ON_DEMAND' && p.purposeType !== 'PSYCHIATRIC')
  }, [packagesQuery.data])

  const malePackages = useMemo(
    () =>
      eligiblePackages.filter(
        (p) => p.applicableGender === 'ALL' || p.applicableGender === 'MALE',
      ),
    [eligiblePackages],
  )
  const femalePackages = useMemo(
    () =>
      eligiblePackages.filter(
        (p) => p.applicableGender === 'ALL' || p.applicableGender === 'FEMALE',
      ),
    [eligiblePackages],
  )

  const initialValues = useMemo<UpsertCorporateContractFormValues>(() => {
    if (editingContract) {
      return {
        contractCode: editingContract.contractCode,
        companyName: editingContract.companyName,
        taxCode: editingContract.taxCode,
        contactPerson: editingContract.contactPerson,
        contactPhone: editingContract.contactPhone,
        defaultPackageMaleId: editingContract.defaultPackageMaleId,
        defaultPackageFemaleId: editingContract.defaultPackageFemaleId,
        expectedHeadcount: editingContract.expectedHeadcount,
        startDate: editingContract.startDate,
        endDate: editingContract.endDate,
        status: editingContract.status,
      }
    }

    const today = getTodayIsoDate()
    return {
      contractCode: '',
      companyName: '',
      taxCode: '',
      contactPerson: '',
      contactPhone: '',
      defaultPackageMaleId: malePackages[0]?.id ?? '',
      defaultPackageFemaleId: femalePackages[0]?.id ?? '',
      expectedHeadcount: 30,
      startDate: today,
      endDate: today,
      status: 'ACTIVE',
    }
  }, [editingContract, malePackages, femalePackages])

  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<UpsertCorporateContractFormValues>({
    resolver: zodResolver(upsertCorporateContractSchema),
    values: initialValues,
  })

  const onSubmit = async (values: UpsertCorporateContractFormValues) => {
    setSubmitError(null)
    const payload: UpsertCorporateContractRequest = {
      contractCode: values.contractCode.trim().toUpperCase(),
      companyName: values.companyName.trim(),
      taxCode: values.taxCode.trim(),
      contactPerson: values.contactPerson.trim(),
      contactPhone: values.contactPhone.trim(),
      defaultPackageMaleId: values.defaultPackageMaleId,
      defaultPackageFemaleId: values.defaultPackageFemaleId,
      expectedHeadcount: values.expectedHeadcount,
      startDate: values.startDate,
      endDate: values.endDate,
      status: values.status,
    }

    try {
      const saved = editingContract
        ? await updateMutation.mutateAsync({ id: editingContract.id, payload })
        : await createMutation.mutateAsync(payload)

      toast.success(
        editingContract
          ? `Đã cập nhật hợp đồng ${saved.contractCode}.`
          : `Đã tạo hợp đồng khám đoàn ${saved.contractCode}.`,
      )
      onSaved?.(saved)
      onClose()
    } catch (err: unknown) {
      setSubmitError(extractApiErrorMessage(err, 'Không thể lưu hợp đồng khám đoàn.'))
    }
  }

  return (
    <Modal
      isOpen
      onClose={onClose}
      size="xl"
      title={
        isEditing
          ? `Sửa hợp đồng khám đoàn — ${editingContract?.contractCode}`
          : 'Tạo hợp đồng khám đoàn mới'
      }
      description="Chọn gói khám mặc định tương thích cho nhân sự Nam và Nữ để tự động áp dụng khi import Excel."
      preventClose={isSubmitting}
      footer={
        <>
          <Button variant="outline" onClick={onClose} disabled={isSubmitting}>
            Hủy bỏ
          </Button>
          <Button
            type="submit"
            form="corporate-contract-form"
            variant="primary"
            isLoading={isSubmitting}
          >
            {isEditing ? 'Lưu cập nhật' : 'Tạo hợp đồng'}
          </Button>
        </>
      }
    >
      <form
        id="corporate-contract-form"
        onSubmit={handleSubmit(onSubmit)}
        noValidate
        className="space-y-4"
      >
        {submitError && (
          <Alert variant="error" title="Không thể lưu hợp đồng">
            {submitError}
          </Alert>
        )}

        <div className="grid grid-cols-1 gap-3.5 sm:grid-cols-3">
          <Input
            id="cc-code"
            label="Mã hợp đồng"
            placeholder="VD: HD-KSK-2026-002"
            className="font-mono uppercase"
            required
            error={errors.contractCode?.message}
            {...register('contractCode')}
          />

          <Input
            id="cc-tax"
            label="Mã số thuế"
            placeholder="VD: 1601234567"
            className="font-mono"
            required
            error={errors.taxCode?.message}
            {...register('taxCode')}
          />

          <Select
            id="cc-status"
            label="Trạng thái hợp đồng"
            required
            options={CORPORATE_CONTRACT_STATUSES.map((s) => ({
              value: s,
              label: CORPORATE_CONTRACT_STATUS_LABELS[s],
            }))}
            error={errors.status?.message}
            {...register('status')}
          />
        </div>

        <Input
          id="cc-company"
          label="Tên doanh nghiệp / tổ chức"
          placeholder="VD: Công ty TNHH..."
          required
          error={errors.companyName?.message}
          {...register('companyName')}
        />

        <div className="grid grid-cols-1 gap-3.5 sm:grid-cols-3">
          <Input
            id="cc-contact"
            label="Người liên hệ (HR)"
            placeholder="VD: Nguyễn Thị Thu Hà"
            required
            className="sm:col-span-2"
            error={errors.contactPerson?.message}
            {...register('contactPerson')}
          />

          <Input
            id="cc-phone"
            label="SĐT liên hệ"
            placeholder="VD: 02963889900"
            className="font-mono"
            required
            error={errors.contactPhone?.message}
            {...register('contactPhone')}
          />
        </div>

        <div className="grid grid-cols-1 gap-3.5 rounded-md border border-[#E2E8F0] bg-[#FAFBFC] p-3.5 sm:grid-cols-2">
          <Select
            id="cc-pkg-male"
            label="Gói khám mặc định — Nhân sự Nam"
            required
            options={[
              {
                value: '',
                label: packagesQuery.isLoading
                  ? 'Đang tải gói khám...'
                  : '— Chọn gói Nam / Chung —',
              },
              ...malePackages.map((p) => ({
                value: p.id,
                label: `${p.packageCode} — ${p.packageName} (${formatCurrencyVnd(p.basePrice)} · ${APPLICABLE_GENDER_LABELS[p.applicableGender]})`,
              })),
            ]}
            error={errors.defaultPackageMaleId?.message}
            {...register('defaultPackageMaleId')}
          />

          <Select
            id="cc-pkg-female"
            label="Gói khám mặc định — Nhân sự Nữ"
            required
            options={[
              {
                value: '',
                label: packagesQuery.isLoading
                  ? 'Đang tải gói khám...'
                  : '— Chọn gói Nữ / Chung —',
              },
              ...femalePackages.map((p) => ({
                value: p.id,
                label: `${p.packageCode} — ${p.packageName} (${formatCurrencyVnd(p.basePrice)} · ${APPLICABLE_GENDER_LABELS[p.applicableGender]})`,
              })),
            ]}
            error={errors.defaultPackageFemaleId?.message}
            {...register('defaultPackageFemaleId')}
          />
        </div>

        <div className="grid grid-cols-1 gap-3.5 sm:grid-cols-3">
          <Input
            id="cc-headcount"
            type="number"
            min={1}
            label="Số lượng dự kiến"
            className="font-mono tabular-nums"
            required
            error={errors.expectedHeadcount?.message}
            {...register('expectedHeadcount', { valueAsNumber: true })}
          />

          <Input
            id="cc-start"
            type="date"
            label="Ngày bắt đầu hiệu lực"
            required
            error={errors.startDate?.message}
            {...register('startDate')}
          />

          <Input
            id="cc-end"
            type="date"
            label="Ngày kết thúc hiệu lực"
            required
            error={errors.endDate?.message}
            {...register('endDate')}
          />
        </div>
      </form>
    </Modal>
  )
}

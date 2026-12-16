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
  DIAGNOSTIC_CATEGORIES,
  DIAGNOSTIC_CATEGORY_LABELS,
  DIAGNOSTIC_RESULT_DATA_TYPES,
  DIAGNOSTIC_RESULT_DATA_TYPE_LABELS,
} from '../../../shared/constants/domain'
import {
  useCreateDiagnosticServiceMutation,
  useUpdateDiagnosticServiceMutation,
} from '../hooks'
import {
  parseOptionalNumber,
  upsertDiagnosticServiceSchema,
  type UpsertDiagnosticServiceFormValues,
} from '../schemas'
import type { DiagnosticServiceDto } from '../types'

export interface DiagnosticServiceFormModalProps {
  isOpen: boolean
  onClose: () => void
  editingService: DiagnosticServiceDto | null
}

export function DiagnosticServiceFormModal({
  isOpen,
  onClose,
  editingService,
}: DiagnosticServiceFormModalProps) {
  if (!isOpen) {
    return null
  }

  return (
    <DiagnosticServiceFormModalInner
      key={editingService?.id ?? 'new-diagnostic-service'}
      onClose={onClose}
      editingService={editingService}
    />
  )
}

function DiagnosticServiceFormModalInner({
  onClose,
  editingService,
}: {
  onClose: () => void
  editingService: DiagnosticServiceDto | null
}) {
  const toast = useToast()
  const createMutation = useCreateDiagnosticServiceMutation()
  const updateMutation = useUpdateDiagnosticServiceMutation()
  const [submitError, setSubmitError] = useState<string | null>(null)

  const isEditing = Boolean(editingService)
  const isSubmitting = createMutation.isPending || updateMutation.isPending

  const initialValues = useMemo<UpsertDiagnosticServiceFormValues>(
    () =>
      editingService
        ? {
            serviceCode: editingService.serviceCode,
            serviceName: editingService.serviceName,
            category: editingService.category,
            resultDataType: editingService.resultDataType,
            unit: editingService.unit ?? '',
            refMinMale:
              editingService.refMinMale !== null ? String(editingService.refMinMale) : '',
            refMaxMale:
              editingService.refMaxMale !== null ? String(editingService.refMaxMale) : '',
            refMinFemale:
              editingService.refMinFemale !== null
                ? String(editingService.refMinFemale)
                : '',
            refMaxFemale:
              editingService.refMaxFemale !== null
                ? String(editingService.refMaxFemale)
                : '',
            refTextNormal: editingService.refTextNormal ?? '',
            defaultPrice: editingService.defaultPrice,
            isActive: editingService.isActive,
          }
        : {
            serviceCode: '',
            serviceName: '',
            category: 'BIOCHEMISTRY',
            resultDataType: 'NUMERIC',
            unit: '',
            refMinMale: '',
            refMaxMale: '',
            refMinFemale: '',
            refMaxFemale: '',
            refTextNormal: '',
            defaultPrice: 45000,
            isActive: true,
          },
    [editingService],
  )

  const {
    register,
    handleSubmit,
    control,
    formState: { errors },
  } = useForm<UpsertDiagnosticServiceFormValues>({
    resolver: zodResolver(upsertDiagnosticServiceSchema),
    defaultValues: initialValues,
  })

  const resultDataType = useWatch({ control, name: 'resultDataType' })
  const isNumericType = resultDataType === 'NUMERIC'

  const onSubmit = async (values: UpsertDiagnosticServiceFormValues) => {
    setSubmitError(null)
    const payload = {
      serviceCode: values.serviceCode.trim().toUpperCase(),
      serviceName: values.serviceName.trim(),
      category: values.category,
      resultDataType: values.resultDataType,
      unit: values.unit.trim() === '' ? null : values.unit.trim(),
      refMinMale: isNumericType ? parseOptionalNumber(values.refMinMale) : null,
      refMaxMale: isNumericType ? parseOptionalNumber(values.refMaxMale) : null,
      refMinFemale: isNumericType ? parseOptionalNumber(values.refMinFemale) : null,
      refMaxFemale: isNumericType ? parseOptionalNumber(values.refMaxFemale) : null,
      refTextNormal:
        values.refTextNormal.trim() === '' ? null : values.refTextNormal.trim(),
      defaultPrice: values.defaultPrice,
      isActive: values.isActive,
    }

    try {
      if (editingService) {
        const updated = await updateMutation.mutateAsync({
          id: editingService.id,
          payload,
        })
        toast.success(`Đã cập nhật dịch vụ CLS "${updated.serviceName}".`)
      } else {
        const created = await createMutation.mutateAsync(payload)
        toast.success(`Đã tạo dịch vụ CLS "${created.serviceName}".`)
      }
      onClose()
    } catch (err: unknown) {
      setSubmitError(
        extractApiErrorMessage(err, 'Không thể lưu dịch vụ cận lâm sàng.'),
      )
    }
  }

  return (
    <Modal
      isOpen
      onClose={onClose}
      title={
        isEditing
          ? `Cập nhật dịch vụ CLS — ${editingService?.serviceCode}`
          : 'Thêm dịch vụ Cận lâm sàng mới'
      }
      description="Hỗ trợ đầy đủ 4 kiểu kết quả (NUMERIC, TEXT, ENUM, PANEL_JSON) và ngưỡng tham chiếu theo giới tính."
      size="lg"
      preventClose={isSubmitting}
      footer={
        <>
          <Button variant="outline" onClick={onClose} disabled={isSubmitting}>
            Hủy bỏ
          </Button>
          <Button
            type="submit"
            form="diagnostic-service-form"
            variant="primary"
            isLoading={isSubmitting}
          >
            {isEditing ? 'Lưu thay đổi' : 'Tạo dịch vụ CLS'}
          </Button>
        </>
      }
    >
      <form
        id="diagnostic-service-form"
        onSubmit={handleSubmit(onSubmit)}
        noValidate
        className="space-y-4"
      >
        {submitError && (
          <Alert variant="error" title="Không thể lưu dịch vụ CLS">
            {submitError}
          </Alert>
        )}

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <Input
            id="cls-code"
            label="Mã dịch vụ CLS"
            placeholder="VD: CLS_GLU, CLS_XRAY_CHEST"
            required
            error={errors.serviceCode?.message}
            {...register('serviceCode')}
          />

          <Select
            id="cls-category"
            label="Nhóm cận lâm sàng"
            required
            options={DIAGNOSTIC_CATEGORIES.map((c) => ({
              value: c,
              label: `${DIAGNOSTIC_CATEGORY_LABELS[c]} (${c})`,
            }))}
            error={errors.category?.message}
            {...register('category')}
          />
        </div>

        <Input
          id="cls-name"
          label="Tên dịch vụ cận lâm sàng"
          placeholder="VD: Định lượng Glucose máu đói"
          required
          error={errors.serviceName?.message}
          {...register('serviceName')}
        />

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
          <Select
            id="cls-datatype"
            label="Kiểu dữ liệu kết quả"
            required
            options={DIAGNOSTIC_RESULT_DATA_TYPES.map((dt) => ({
              value: dt,
              label: DIAGNOSTIC_RESULT_DATA_TYPE_LABELS[dt],
            }))}
            error={errors.resultDataType?.message}
            {...register('resultDataType')}
          />

          <Input
            id="cls-unit"
            label="Đơn vị đo (nếu có)"
            placeholder="VD: mmol/L, U/L, µmol/L"
            error={errors.unit?.message}
            {...register('unit')}
          />

          <Input
            id="cls-price"
            type="number"
            min={0}
            step={1000}
            label="Đơn giá lẻ mặc định (VND)"
            required
            error={errors.defaultPrice?.message}
            {...register('defaultPrice', { valueAsNumber: true })}
          />
        </div>

        {isNumericType ? (
          <div className="rounded-xl border border-teal-200 bg-teal-50/40 p-4 space-y-3">
            <p className="text-xs font-semibold text-teal-950">
              Khoảng tham chiếu định lượng bình thường theo giới tính
            </p>
            <div className="grid grid-cols-2 gap-3 sm:grid-cols-4">
              <Input
                id="cls-min-m"
                type="number"
                step="any"
                label="Tối thiểu (Nam)"
                placeholder="VD: 3.9"
                error={errors.refMinMale?.message}
                {...register('refMinMale')}
              />
              <Input
                id="cls-max-m"
                type="number"
                step="any"
                label="Tối đa (Nam)"
                placeholder="VD: 6.4"
                error={errors.refMaxMale?.message}
                {...register('refMaxMale')}
              />
              <Input
                id="cls-min-f"
                type="number"
                step="any"
                label="Tối thiểu (Nữ)"
                placeholder="VD: 3.9"
                error={errors.refMinFemale?.message}
                {...register('refMinFemale')}
              />
              <Input
                id="cls-max-f"
                type="number"
                step="any"
                label="Tối đa (Nữ)"
                placeholder="VD: 6.4"
                error={errors.refMaxFemale?.message}
                {...register('refMaxFemale')}
              />
            </div>
          </div>
        ) : (
          <Alert variant="info" title={`Kiểu kết quả: ${DIAGNOSTIC_RESULT_DATA_TYPE_LABELS[resultDataType]}`}>
            {resultDataType === 'PANEL_JSON'
              ? 'Dùng cho xét nghiệm đa thông số (như Tổng phân tích tế bào máu hoặc Tổng phân tích nước tiểu 10 thông số).'
              : resultDataType === 'ENUM'
                ? 'Dùng cho xét nghiệm định tính chọn giá trị chuẩn hóa (VD: Âm tính / Dương tính).'
                : 'Dùng cho Chẩn đoán hình ảnh & Thăm dò chức năng trả kết quả mô tả nhận định.'}
          </Alert>
        )}

        <Input
          id="cls-reftext"
          label="Mô tả nhận định bình thường (refTextNormal — tùy chọn)"
          placeholder="VD: Hình ảnh tim phổi trong giới hạn bình thường"
          error={errors.refTextNormal?.message}
          {...register('refTextNormal')}
        />

        <label className="flex items-center gap-2.5 rounded-lg border border-slate-200 bg-slate-50 px-3.5 py-2.5 text-xs font-medium text-slate-800">
          <input
            type="checkbox"
            className="h-4 w-4 rounded border-slate-300 text-teal-700 focus:ring-teal-600"
            {...register('isActive')}
          />
          <span>Đang hoạt động trong danh mục chỉ định cận lâm sàng</span>
        </label>
      </form>
    </Modal>
  )
}

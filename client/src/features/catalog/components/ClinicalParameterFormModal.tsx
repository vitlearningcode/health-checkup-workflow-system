import { zodResolver } from '@hookform/resolvers/zod'
import { ListPlus, Plus, Sparkles, Trash2 } from 'lucide-react'
import { useMemo, useState } from 'react'
import { useFieldArray, useForm, useWatch } from 'react-hook-form'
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
  CLINICAL_PARAMETER_DATA_TYPES,
  CLINICAL_PARAMETER_DATA_TYPE_LABELS,
} from '../../../shared/constants/domain'
import type { SpecialtyDto } from '../../iam/types'
import {
  useAddClinicalParameterMutation,
  useUpdateClinicalParameterMutation,
} from '../hooks'
import {
  clinicalParameterSchema,
  parseEnumOptionsJson,
  serializeEnumOptionsJson,
  toNullableNumber,
  type ClinicalParameterFormValues,
} from '../schemas'
import type { ClinicalParameterDefDto } from '../types'

export interface ClinicalParameterFormModalProps {
  isOpen: boolean
  onClose: () => void
  templateId: string
  editingParam: ClinicalParameterDefDto | null
  leafSpecialties: readonly SpecialtyDto[]
  defaultSpecialtyId?: string
  nextDisplayOrder?: number
}

export function ClinicalParameterFormModal({
  isOpen,
  onClose,
  templateId,
  editingParam,
  leafSpecialties,
  defaultSpecialtyId,
  nextDisplayOrder = 1,
}: ClinicalParameterFormModalProps) {
  if (!isOpen) {
    return null
  }

  return (
    <ClinicalParameterFormModalInner
      key={editingParam?.id ?? `new-param-${defaultSpecialtyId ?? 'default'}`}
      onClose={onClose}
      templateId={templateId}
      editingParam={editingParam}
      leafSpecialties={leafSpecialties}
      defaultSpecialtyId={defaultSpecialtyId}
      nextDisplayOrder={nextDisplayOrder}
    />
  )
}

function ClinicalParameterFormModalInner({
  onClose,
  templateId,
  editingParam,
  leafSpecialties,
  defaultSpecialtyId,
  nextDisplayOrder,
}: {
  onClose: () => void
  templateId: string
  editingParam: ClinicalParameterDefDto | null
  leafSpecialties: readonly SpecialtyDto[]
  defaultSpecialtyId?: string
  nextDisplayOrder: number
}) {
  const toast = useToast()
  const addMutation = useAddClinicalParameterMutation(templateId)
  const updateMutation = useUpdateClinicalParameterMutation(templateId)
  const [submitError, setSubmitError] = useState<string | null>(null)

  const isEditing = Boolean(editingParam)
  const isSubmitting = addMutation.isPending || updateMutation.isPending

  const initialValues = useMemo<ClinicalParameterFormValues>(() => {
    if (editingParam) {
      const parsedOptions = parseEnumOptionsJson(editingParam.enumOptionsJson)
      return {
        specialtyId: editingParam.specialtyId,
        paramCode: editingParam.paramCode,
        paramName: editingParam.paramName,
        subGroup: editingParam.subGroup ?? '',
        dataType: editingParam.dataType,
        unit: editingParam.unit ?? '',
        enumOptions:
          parsedOptions.length > 0
            ? parsedOptions
            : [
                { code: 'NORMAL', label: 'Bình thường' },
                { code: 'OTHER', label: 'Bất thường khác' },
              ],
        validMin: editingParam.validMin !== null ? String(editingParam.validMin) : '',
        validMax: editingParam.validMax !== null ? String(editingParam.validMax) : '',
        normalMinMale:
          editingParam.normalMinMale !== null ? String(editingParam.normalMinMale) : '',
        normalMaxMale:
          editingParam.normalMaxMale !== null ? String(editingParam.normalMaxMale) : '',
        normalMinFemale:
          editingParam.normalMinFemale !== null
            ? String(editingParam.normalMinFemale)
            : '',
        normalMaxFemale:
          editingParam.normalMaxFemale !== null
            ? String(editingParam.normalMaxFemale)
            : '',
        isRequired: editingParam.isRequired,
        applicableGender: editingParam.applicableGender,
        displayOrder: editingParam.displayOrder,
      }
    }

    return {
      specialtyId: defaultSpecialtyId || leafSpecialties[0]?.id || '',
      paramCode: '',
      paramName: '',
      subGroup: '',
      dataType: 'TEXT',
      unit: '',
      enumOptions: [
        { code: 'NORMAL', label: 'Bình thường' },
        { code: 'OTHER', label: 'Bất thường khác' },
      ],
      validMin: '',
      validMax: '',
      normalMinMale: '',
      normalMaxMale: '',
      normalMinFemale: '',
      normalMaxFemale: '',
      isRequired: true,
      applicableGender: 'ALL',
      displayOrder: nextDisplayOrder,
    }
  }, [editingParam, defaultSpecialtyId, leafSpecialties, nextDisplayOrder])

  const {
    register,
    handleSubmit,
    control,
    formState: { errors },
  } = useForm<ClinicalParameterFormValues>({
    resolver: zodResolver(clinicalParameterSchema),
    defaultValues: initialValues,
  })

  const { fields, append, remove, replace } = useFieldArray({
    control,
    name: 'enumOptions',
  })

  const dataType = useWatch({ control, name: 'dataType' })

  const applyStandardStatusPreset = () => {
    replace([
      { code: 'NORMAL', label: 'Bình thường' },
      { code: 'ABNORMAL', label: 'Phát hiện bất thường' },
      { code: 'OTHER', label: 'Bất thường khác' },
    ])
  }

  const onSubmit = async (values: ClinicalParameterFormValues) => {
    setSubmitError(null)
    const isEnum = values.dataType === 'ENUM'
    const isNumeric = values.dataType === 'NUMERIC'

    const payload = {
      specialtyId: values.specialtyId,
      paramCode: values.paramCode.trim().toUpperCase(),
      paramName: values.paramName.trim(),
      subGroup: values.subGroup.trim() === '' ? null : values.subGroup.trim(),
      dataType: values.dataType,
      unit: isNumeric && values.unit.trim() !== '' ? values.unit.trim() : null,
      enumOptionsJson: isEnum ? serializeEnumOptionsJson(values.enumOptions) : null,
      validMin: isNumeric ? toNullableNumber(values.validMin) : null,
      validMax: isNumeric ? toNullableNumber(values.validMax) : null,
      normalMinMale: isNumeric ? toNullableNumber(values.normalMinMale) : null,
      normalMaxMale: isNumeric ? toNullableNumber(values.normalMaxMale) : null,
      normalMinFemale: isNumeric ? toNullableNumber(values.normalMinFemale) : null,
      normalMaxFemale: isNumeric ? toNullableNumber(values.normalMaxFemale) : null,
      isRequired: values.isRequired,
      applicableGender: values.applicableGender,
      displayOrder: values.displayOrder,
    }

    try {
      if (editingParam) {
        const updated = await updateMutation.mutateAsync({
          paramId: editingParam.id,
          payload,
        })
        toast.success(`Đã cập nhật tham số "${updated.paramName}" (${updated.paramCode}).`)
      } else {
        const created = await addMutation.mutateAsync(payload)
        toast.success(`Đã thêm tham số "${created.paramName}" (${created.paramCode}).`)
      }
      onClose()
    } catch (err: unknown) {
      setSubmitError(
        extractApiErrorMessage(err, 'Không thể lưu cấu hình tham số lâm sàng.'),
      )
    }
  }

  const enumArrayError =
    errors.enumOptions?.message ?? errors.enumOptions?.root?.message

  return (
    <Modal
      isOpen
      onClose={onClose}
      title={
        isEditing
          ? `Sửa tham số lâm sàng — ${editingParam?.paramCode}`
          : 'Thêm tham số lâm sàng vào Biểu mẫu DRAFT'
      }
      description="Tham số lâm sàng được gắn vào chuyên khoa lá để tự động sinh biểu mẫu khám động."
      size="xl"
      preventClose={isSubmitting}
      footer={
        <>
          <Button variant="outline" onClick={onClose} disabled={isSubmitting}>
            Hủy bỏ
          </Button>
          <Button
            type="submit"
            form="clinical-param-form"
            variant="primary"
            isLoading={isSubmitting}
          >
            {isEditing ? 'Lưu thay đổi' : 'Thêm tham số'}
          </Button>
        </>
      }
    >
      <form
        id="clinical-param-form"
        onSubmit={handleSubmit(onSubmit)}
        noValidate
        className="space-y-4"
      >
        {submitError && (
          <Alert variant="error" title="Không thể lưu tham số">
            {submitError}
          </Alert>
        )}

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <Select
            id="cp-specialty"
            label="Chuyên khoa lá thực hiện"
            required
            options={[
              { value: '', label: '— Chọn chuyên khoa lá —' },
              ...leafSpecialties.map((s) => ({
                value: s.id,
                label: `${s.name} (${s.code})`,
              })),
            ]}
            error={errors.specialtyId?.message}
            {...register('specialtyId')}
          />

          <Input
            id="cp-subgroup"
            label="Nhóm con hiển thị (subGroup — tùy chọn)"
            placeholder="VD: Tuần hoàn, Thị lực, Thính lực"
            error={errors.subGroup?.message}
            {...register('subGroup')}
          />

          <Input
            id="cp-code"
            label="Mã tham số (paramCode)"
            placeholder="VD: TH_HEART_RATE, MAT_SAC_GIAC"
            required
            error={errors.paramCode?.message}
            {...register('paramCode')}
          />

          <Input
            id="cp-name"
            label="Tên chỉ tiêu / câu hỏi khám"
            placeholder="VD: Nhịp tim khi khám, Sắc giác"
            required
            error={errors.paramName?.message}
            {...register('paramName')}
          />
        </div>

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
          <Select
            id="cp-datatype"
            label="Kiểu dữ liệu nhập kết quả"
            required
            options={CLINICAL_PARAMETER_DATA_TYPES.map((dt) => ({
              value: dt,
              label: CLINICAL_PARAMETER_DATA_TYPE_LABELS[dt],
            }))}
            error={errors.dataType?.message}
            {...register('dataType')}
          />

          <Select
            id="cp-gender"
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
            id="cp-order"
            type="number"
            min={1}
            step={1}
            label="Thứ tự hiển thị"
            required
            error={errors.displayOrder?.message}
            {...register('displayOrder', { valueAsNumber: true })}
          />
        </div>

        {/* Visual ENUM Options Builder (zero raw JSON typing!) */}
        {dataType === 'ENUM' && (
          <div className="rounded-xl border border-teal-200 bg-teal-50/40 p-4 space-y-3">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <div className="flex items-center gap-2">
                <ListPlus className="h-4 w-4 text-teal-700" />
                <p className="text-xs font-semibold text-teal-950">
                  Danh sách lựa chọn (ENUM) — Tự động chuẩn hóa dữ liệu
                </p>
              </div>
              <div className="flex items-center gap-2">
                <Button
                  variant="outline"
                  size="xs"
                  leftIcon={<Sparkles className="h-3 w-3 text-teal-700" />}
                  onClick={applyStandardStatusPreset}
                >
                  Mẫu Bình thường / Bất thường
                </Button>
                <Button
                  variant="secondary"
                  size="xs"
                  leftIcon={<Plus className="h-3.5 w-3.5" />}
                  onClick={() => append({ code: '', label: '' })}
                >
                  Thêm lựa chọn
                </Button>
              </div>
            </div>

            <div className="space-y-2">
              {fields.map((field, index) => (
                <div
                  key={field.id}
                  className="grid grid-cols-12 items-start gap-2 rounded-lg border border-slate-200 bg-white p-2.5"
                >
                  <div className="col-span-5">
                    <Input
                      placeholder="Mã (VD: NORMAL, 10/10)"
                      error={errors.enumOptions?.[index]?.code?.message}
                      {...register(`enumOptions.${index}.code`)}
                    />
                  </div>
                  <div className="col-span-6">
                    <Input
                      placeholder="Nhãn hiển thị (VD: Bình thường)"
                      error={errors.enumOptions?.[index]?.label?.message}
                      {...register(`enumOptions.${index}.label`)}
                    />
                  </div>
                  <div className="col-span-1 flex h-9 items-center justify-center">
                    <button
                      type="button"
                      aria-label="Xóa lựa chọn"
                      disabled={fields.length <= 1}
                      onClick={() => remove(index)}
                      className="rounded p-1.5 text-slate-400 hover:bg-rose-50 hover:text-rose-600 disabled:opacity-30"
                    >
                      <Trash2 className="h-4 w-4" />
                    </button>
                  </div>
                </div>
              ))}
            </div>

            {enumArrayError && (
              <p className="text-xs font-medium text-rose-600">{enumArrayError}</p>
            )}
          </div>
        )}

        {/* Numeric Bounds & Gender Normal Ranges */}
        {dataType === 'NUMERIC' && (
          <div className="rounded-xl border border-teal-200 bg-teal-50/40 p-4 space-y-3">
            <p className="text-xs font-semibold text-teal-950">
              Đơn vị đo &amp; Ngưỡng kiểm soát giá trị định lượng
            </p>

            <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
              <Input
                id="cp-unit"
                label="Đơn vị đo"
                placeholder="VD: lần/phút, m, mmHg"
                error={errors.unit?.message}
                {...register('unit')}
              />
              <Input
                id="cp-valid-min"
                type="number"
                step="any"
                label="Ngưỡng hợp lệ tối thiểu (validMin)"
                placeholder="VD: 30"
                error={errors.validMin?.message}
                {...register('validMin')}
              />
              <Input
                id="cp-valid-max"
                type="number"
                step="any"
                label="Ngưỡng hợp lệ tối đa (validMax)"
                placeholder="VD: 240"
                error={errors.validMax?.message}
                {...register('validMax')}
              />
            </div>

            <div className="grid grid-cols-2 gap-3 sm:grid-cols-4">
              <Input
                id="cp-norm-min-m"
                type="number"
                step="any"
                label="Bình thường Min (Nam)"
                placeholder="VD: 60"
                error={errors.normalMinMale?.message}
                {...register('normalMinMale')}
              />
              <Input
                id="cp-norm-max-m"
                type="number"
                step="any"
                label="Bình thường Max (Nam)"
                placeholder="VD: 100"
                error={errors.normalMaxMale?.message}
                {...register('normalMaxMale')}
              />
              <Input
                id="cp-norm-min-f"
                type="number"
                step="any"
                label="Bình thường Min (Nữ)"
                placeholder="VD: 60"
                error={errors.normalMinFemale?.message}
                {...register('normalMinFemale')}
              />
              <Input
                id="cp-norm-max-f"
                type="number"
                step="any"
                label="Bình thường Max (Nữ)"
                placeholder="VD: 100"
                error={errors.normalMaxFemale?.message}
                {...register('normalMaxFemale')}
              />
            </div>
          </div>
        )}

        <label className="flex items-center gap-2.5 rounded-lg border border-slate-200 bg-slate-50 px-3.5 py-2.5 text-xs font-medium text-slate-800">
          <input
            type="checkbox"
            className="h-4 w-4 rounded border-slate-300 text-teal-700 focus:ring-teal-600"
            {...register('isRequired')}
          />
          <span>Bắt buộc nhập kết quả khi bác sĩ hoàn tất khám chuyên khoa</span>
        </label>
      </form>
    </Modal>
  )
}

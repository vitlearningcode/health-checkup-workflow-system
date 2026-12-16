import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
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
  CONCLUSION_MODES,
  CONCLUSION_MODE_LABELS,
} from '../../../shared/constants/domain'
import { getTodayIsoDate } from '../../../shared/utils/format'
import { useCreateTemplateMutation } from '../hooks'
import {
  createTemplateSchema,
  toNullableNumber,
  type CreateTemplateFormValues,
} from '../schemas'

export interface CreateTemplateModalProps {
  isOpen: boolean
  onClose: () => void
}

export function CreateTemplateModal({ isOpen, onClose }: CreateTemplateModalProps) {
  if (!isOpen) {
    return null
  }
  return <CreateTemplateModalInner onClose={onClose} />
}

function CreateTemplateModalInner({ onClose }: { onClose: () => void }) {
  const toast = useToast()
  const navigate = useNavigate()
  const createMutation = useCreateTemplateMutation()
  const [submitError, setSubmitError] = useState<string | null>(null)

  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<CreateTemplateFormValues>({
    resolver: zodResolver(createTemplateSchema),
    defaultValues: {
      formCode: 'TT25_PL24_MAU03_ADULT',
      versionNo: '',
      title: 'Giấy khám sức khỏe dành cho người từ đủ 18 tuổi trở lên (Mẫu số 03)',
      legalBasis:
        'Thông tư 32/2023/TT-BYT sửa đổi, bổ sung bởi Thông tư 25/2026/TT-BYT (Phụ lục XXIV)',
      minAgeYears: 18,
      maxAgeYears: '',
      conclusionMode: 'CLASSIFICATION_1_5',
      effectiveFrom: getTodayIsoDate(),
      effectiveTo: '',
    },
  })

  const onSubmit = async (values: CreateTemplateFormValues) => {
    setSubmitError(null)
    try {
      const created = await createMutation.mutateAsync({
        formCode: values.formCode.trim().toUpperCase(),
        versionNo: toNullableNumber(values.versionNo),
        title: values.title.trim(),
        legalBasis: values.legalBasis.trim(),
        minAgeYears: values.minAgeYears,
        maxAgeYears: toNullableNumber(values.maxAgeYears),
        conclusionMode: values.conclusionMode,
        effectiveFrom: values.effectiveFrom,
        effectiveTo: values.effectiveTo.trim() === '' ? null : values.effectiveTo.trim(),
      })
      toast.success(
        `Đã khởi tạo bản nháp (DRAFT) biểu mẫu ${created.formCode} v${created.versionNo}.`,
      )
      onClose()
      navigate(`/catalog/templates/${created.id}`)
    } catch (err: unknown) {
      setSubmitError(
        extractApiErrorMessage(err, 'Không thể tạo phiên bản biểu mẫu mới.'),
      )
    }
  }

  return (
    <Modal
      isOpen
      onClose={onClose}
      title="Tạo phiên bản Biểu mẫu KSK mới (DRAFT)"
      description="Biểu mẫu mới luôn khởi tạo ở trạng thái DRAFT để cho phép cấu hình bộ tham số lâm sàng trước khi Kích hoạt."
      size="lg"
      preventClose={createMutation.isPending}
      footer={
        <>
          <Button
            variant="outline"
            onClick={onClose}
            disabled={createMutation.isPending}
          >
            Hủy bỏ
          </Button>
          <Button
            type="submit"
            form="create-template-form"
            variant="primary"
            isLoading={createMutation.isPending}
          >
            Tạo bản nháp DRAFT
          </Button>
        </>
      }
    >
      <form
        id="create-template-form"
        onSubmit={handleSubmit(onSubmit)}
        noValidate
        className="space-y-4"
      >
        {submitError && (
          <Alert variant="error" title="Không thể tạo biểu mẫu">
            {submitError}
          </Alert>
        )}

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
          <div className="sm:col-span-2">
            <Input
              id="tpl-code"
              label="Mã biểu mẫu (formCode)"
              placeholder="VD: TT25_PL24_MAU03_ADULT"
              required
              error={errors.formCode?.message}
              {...register('formCode')}
            />
          </div>

          <Input
            id="tpl-ver"
            type="number"
            min={1}
            step={1}
            label="Số phiên bản (tùy chọn)"
            placeholder="Tự tăng nếu để trống"
            error={errors.versionNo?.message}
            {...register('versionNo')}
          />
        </div>

        <Input
          id="tpl-title"
          label="Tiêu đề biểu mẫu pháp lý"
          required
          error={errors.title?.message}
          {...register('title')}
        />

        <Input
          id="tpl-legal"
          label="Căn cứ pháp lý"
          required
          error={errors.legalBasis?.message}
          {...register('legalBasis')}
        />

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
          <Input
            id="tpl-min-age"
            type="number"
            min={0}
            max={150}
            step={1}
            label="Độ tuổi tối thiểu"
            required
            error={errors.minAgeYears?.message}
            {...register('minAgeYears', { valueAsNumber: true })}
          />

          <Input
            id="tpl-max-age"
            type="number"
            min={0}
            max={150}
            step={1}
            label="Độ tuổi tối đa (tùy chọn)"
            placeholder="Không giới hạn"
            error={errors.maxAgeYears?.message}
            {...register('maxAgeYears')}
          />

          <Select
            id="tpl-mode"
            label="Chế độ kết luận"
            required
            options={CONCLUSION_MODES.map((m) => ({
              value: m,
              label: CONCLUSION_MODE_LABELS[m],
            }))}
            error={errors.conclusionMode?.message}
            {...register('conclusionMode')}
          />
        </div>

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <Input
            id="tpl-from"
            type="date"
            label="Ngày bắt đầu hiệu lực"
            required
            error={errors.effectiveFrom?.message}
            {...register('effectiveFrom')}
          />

          <Input
            id="tpl-to"
            type="date"
            label="Ngày kết thúc hiệu lực (tùy chọn)"
            error={errors.effectiveTo?.message}
            {...register('effectiveTo')}
          />
        </div>
      </form>
    </Modal>
  )
}

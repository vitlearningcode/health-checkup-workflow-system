import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { extractApiErrorMessage } from '../../../shared/api/problemDetails'
import { Alert, Button, Input, Modal, useToast } from '../../../shared/components/ui'
import { formatCurrencyVnd } from '../../../shared/utils/format'
import { useUpdateSpecialtyPriceMutation } from '../hooks'
import {
  updateSpecialtyPriceSchema,
  type UpdateSpecialtyPriceFormValues,
} from '../schemas'
import type { SpecialtyDto } from '../types'

export interface SpecialtyPriceModalProps {
  specialty: SpecialtyDto | null
  onClose: () => void
}

export function SpecialtyPriceModal({ specialty, onClose }: SpecialtyPriceModalProps) {
  if (!specialty) {
    return null
  }

  return (
    <SpecialtyPriceModalInner
      key={specialty.id}
      specialty={specialty}
      onClose={onClose}
    />
  )
}

function SpecialtyPriceModalInner({
  specialty,
  onClose,
}: {
  specialty: SpecialtyDto
  onClose: () => void
}) {
  const toast = useToast()
  const updatePriceMutation = useUpdateSpecialtyPriceMutation()
  const [submitError, setSubmitError] = useState<string | null>(null)

  const {
    register,
    handleSubmit,
    control,
    formState: { errors },
  } = useForm<UpdateSpecialtyPriceFormValues>({
    resolver: zodResolver(updateSpecialtyPriceSchema),
    defaultValues: {
      defaultPrice: specialty.defaultPrice,
    },
  })

  const previewPrice = useWatch({ control, name: 'defaultPrice' })

  const onSubmit = async (values: UpdateSpecialtyPriceFormValues) => {
    setSubmitError(null)
    try {
      const updated = await updatePriceMutation.mutateAsync({
        id: specialty.id,
        payload: { defaultPrice: values.defaultPrice },
      })
      toast.success(
        `Đã cập nhật đơn giá lẻ "${updated.name}" thành ${formatCurrencyVnd(updated.defaultPrice)}.`,
      )
      onClose()
    } catch (err: unknown) {
      setSubmitError(extractApiErrorMessage(err, 'Không thể cập nhật đơn giá khám lẻ.'))
    }
  }

  return (
    <Modal
      isOpen
      onClose={onClose}
      title="Cập nhật nhanh đơn giá khám lẻ"
      description={`Chuyên khoa: ${specialty.name} (${specialty.code})`}
      size="sm"
      preventClose={updatePriceMutation.isPending}
      footer={
        <>
          <Button
            variant="outline"
            onClick={onClose}
            disabled={updatePriceMutation.isPending}
          >
            Hủy bỏ
          </Button>
          <Button
            type="submit"
            form="specialty-price-form"
            variant="primary"
            isLoading={updatePriceMutation.isPending}
          >
            Lưu đơn giá
          </Button>
        </>
      }
    >
      <form
        id="specialty-price-form"
        onSubmit={handleSubmit(onSubmit)}
        noValidate
        className="space-y-4"
      >
        {submitError && (
          <Alert variant="error" title="Không thể cập nhật giá">
            {submitError}
          </Alert>
        )}

        <div className="rounded-lg bg-slate-50 p-3 text-xs text-slate-600">
          <div className="flex items-center justify-between">
            <span>Đơn giá hiện tại:</span>
            <span className="font-semibold text-slate-900">
              {formatCurrencyVnd(specialty.defaultPrice)}
            </span>
          </div>
          <div className="mt-1 flex items-center justify-between">
            <span>Đơn giá mới (xem trước):</span>
            <span className="font-bold text-teal-700">
              {formatCurrencyVnd(Number.isFinite(previewPrice) ? previewPrice : 0)}
            </span>
          </div>
        </div>

        <Input
          id="quick-spec-price"
          type="number"
          min={0}
          step={1000}
          label="Đơn giá khám lẻ mới (VND)"
          required
          autoFocus
          helperText="Thay đổi giá mặc định không làm ảnh hưởng các hồ sơ KSK đã chụp price_snapshot."
          error={errors.defaultPrice?.message}
          {...register('defaultPrice', { valueAsNumber: true })}
        />
      </form>
    </Modal>
  )
}

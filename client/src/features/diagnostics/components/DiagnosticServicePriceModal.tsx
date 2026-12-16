import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { extractApiErrorMessage } from '../../../shared/api/problemDetails'
import { Alert, Button, Input, Modal, useToast } from '../../../shared/components/ui'
import { formatCurrencyVnd } from '../../../shared/utils/format'
import { useUpdateDiagnosticServicePriceMutation } from '../hooks'
import {
  updateDiagnosticServicePriceSchema,
  type UpdateDiagnosticServicePriceFormValues,
} from '../schemas'
import type { DiagnosticServiceDto } from '../types'

export interface DiagnosticServicePriceModalProps {
  service: DiagnosticServiceDto | null
  onClose: () => void
}

export function DiagnosticServicePriceModal({
  service,
  onClose,
}: DiagnosticServicePriceModalProps) {
  if (!service) {
    return null
  }

  return (
    <DiagnosticServicePriceModalInner
      key={service.id}
      service={service}
      onClose={onClose}
    />
  )
}

function DiagnosticServicePriceModalInner({
  service,
  onClose,
}: {
  service: DiagnosticServiceDto
  onClose: () => void
}) {
  const toast = useToast()
  const updatePriceMutation = useUpdateDiagnosticServicePriceMutation()
  const [submitError, setSubmitError] = useState<string | null>(null)

  const {
    register,
    handleSubmit,
    control,
    formState: { errors },
  } = useForm<UpdateDiagnosticServicePriceFormValues>({
    resolver: zodResolver(updateDiagnosticServicePriceSchema),
    defaultValues: {
      defaultPrice: service.defaultPrice,
    },
  })

  const previewPrice = useWatch({ control, name: 'defaultPrice' })

  const onSubmit = async (values: UpdateDiagnosticServicePriceFormValues) => {
    setSubmitError(null)
    try {
      const updated = await updatePriceMutation.mutateAsync({
        id: service.id,
        payload: { defaultPrice: values.defaultPrice },
      })
      toast.success(
        `Đã cập nhật đơn giá CLS "${updated.serviceCode}" thành ${formatCurrencyVnd(updated.defaultPrice)}.`,
      )
      onClose()
    } catch (err: unknown) {
      setSubmitError(
        extractApiErrorMessage(err, 'Không thể cập nhật đơn giá dịch vụ CLS.'),
      )
    }
  }

  return (
    <Modal
      isOpen
      onClose={onClose}
      title="Cập nhật nhanh đơn giá Cận lâm sàng"
      description={`${service.serviceName} (${service.serviceCode})`}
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
            form="cls-price-form"
            variant="primary"
            isLoading={updatePriceMutation.isPending}
          >
            Lưu đơn giá
          </Button>
        </>
      }
    >
      <form
        id="cls-price-form"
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
              {formatCurrencyVnd(service.defaultPrice)}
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
          id="quick-cls-price"
          type="number"
          min={0}
          step={1000}
          label="Đơn giá lẻ mặc định mới (VND)"
          required
          autoFocus
          helperText="Bảo toàn toàn bộ price_snapshot của các chỉ định cận lâm sàng đã phát sinh."
          error={errors.defaultPrice?.message}
          {...register('defaultPrice', { valueAsNumber: true })}
        />
      </form>
    </Modal>
  )
}

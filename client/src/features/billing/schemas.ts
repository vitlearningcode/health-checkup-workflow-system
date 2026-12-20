import { z } from 'zod'
import { INTAKE_PAYMENT_METHODS } from '../../shared/constants/domain'

export const confirmPaymentSchema = z.object({
  paymentMethod: z.enum(INTAKE_PAYMENT_METHODS, {
    error: 'Vui lòng chọn phương thức thanh toán.',
  }),
  cashierNote: z
    .string()
    .trim()
    .max(255, 'Ghi chú thu ngân tối đa 255 ký tự.'),
})

export type ConfirmPaymentFormValues = z.infer<typeof confirmPaymentSchema>

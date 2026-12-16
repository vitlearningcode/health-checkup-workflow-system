import { z } from 'zod'
import { KSK_ROLES } from '../../shared/constants/domain'

const isoDateRegex = /^\d{4}-\d{2}-\d{2}$/

export const createUserSchema = z.object({
  username: z
    .string()
    .trim()
    .min(1, 'Tên đăng nhập không được để trống.')
    .max(64, 'Tên đăng nhập tối đa 64 ký tự.')
    .regex(
      /^[a-zA-Z0-9._-]+$/,
      "Tên đăng nhập chỉ được chứa chữ cái, chữ số và ký tự '.', '_', '-'.",
    ),
  password: z
    .string()
    .min(8, 'Mật khẩu phải có ít nhất 8 ký tự.')
    .max(128, 'Mật khẩu tối đa 128 ký tự.'),
  fullName: z
    .string()
    .trim()
    .min(1, 'Họ và tên không được để trống.')
    .max(150, 'Họ và tên tối đa 150 ký tự.'),
  email: z
    .string()
    .trim()
    .max(150, 'Email tối đa 150 ký tự.')
    .refine((val) => val === '' || /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(val), {
      message: 'Định dạng email không hợp lệ.',
    }),
  roles: z
    .array(z.enum(KSK_ROLES))
    .min(1, 'Tài khoản phải được gán ít nhất một vai trò.'),
  isActive: z.boolean(),
})

export type CreateUserFormValues = z.infer<typeof createUserSchema>

export const upsertPractitionerSchema = z
  .object({
    userAccountId: z.string().trim(),
    practitionerCode: z
      .string()
      .trim()
      .min(1, 'Mã nhân sự y tế không được để trống.')
      .max(32, 'Mã nhân sự y tế tối đa 32 ký tự.'),
    fullName: z
      .string()
      .trim()
      .min(1, 'Họ và tên nhân sự không được để trống.')
      .max(150, 'Họ và tên tối đa 150 ký tự.'),
    professionalTitle: z
      .string()
      .trim()
      .min(1, 'Chức danh chuyên môn không được để trống.')
      .max(80, 'Chức danh chuyên môn tối đa 80 ký tự.'),
    licenseNumber: z
      .string()
      .trim()
      .min(1, 'Số giấy phép hành nghề không được để trống.')
      .max(64, 'Số giấy phép hành nghề tối đa 64 ký tự.'),
    licenseIssuedDate: z
      .string()
      .trim()
      .regex(isoDateRegex, 'Vui lòng chọn ngày cấp giấy phép hợp lệ.'),
    licenseExpiryDate: z
      .string()
      .trim()
      .refine((val) => val === '' || isoDateRegex.test(val), {
        message: 'Ngày hết hạn không hợp lệ.',
      }),
    canConcludeKsk: z.boolean(),
    signatureImageUrl: z.string().trim().max(255, 'Đường dẫn chữ ký tối đa 255 ký tự.'),
    isActive: z.boolean(),
  })
  .refine(
    (data) =>
      data.licenseExpiryDate === '' || data.licenseExpiryDate > data.licenseIssuedDate,
    {
      message: 'Ngày hết hạn giấy phép hành nghề phải sau ngày cấp.',
      path: ['licenseExpiryDate'],
    },
  )

export type UpsertPractitionerFormValues = z.infer<typeof upsertPractitionerSchema>

export const assignPractitionerSpecialtySchema = z
  .object({
    specialtyId: z.string().trim().min(1, 'Vui lòng chọn chuyên khoa phân công.'),
    assignmentDecisionNo: z
      .string()
      .trim()
      .min(1, 'Số quyết định phân công không được để trống.')
      .max(80, 'Số quyết định phân công tối đa 80 ký tự.'),
    effectiveFrom: z
      .string()
      .trim()
      .regex(isoDateRegex, 'Vui lòng chọn ngày bắt đầu hiệu lực.'),
    effectiveTo: z
      .string()
      .trim()
      .refine((val) => val === '' || isoDateRegex.test(val), {
        message: 'Ngày kết thúc không hợp lệ.',
      }),
    isActive: z.boolean(),
  })
  .refine(
    (data) => data.effectiveTo === '' || data.effectiveTo >= data.effectiveFrom,
    {
      message: 'Ngày kết thúc phân công phải lớn hơn hoặc bằng ngày bắt đầu hiệu lực.',
      path: ['effectiveTo'],
    },
  )

export type AssignPractitionerSpecialtyFormValues = z.infer<
  typeof assignPractitionerSpecialtySchema
>

export const upsertSpecialtySchema = z
  .object({
    parentSpecialtyId: z.string().trim(),
    code: z
      .string()
      .trim()
      .min(1, 'Mã chuyên khoa không được để trống.')
      .max(32, 'Mã chuyên khoa tối đa 32 ký tự.'),
    name: z
      .string()
      .trim()
      .min(1, 'Tên chuyên khoa không được để trống.')
      .max(120, 'Tên chuyên khoa tối đa 120 ký tự.'),
    isLeaf: z.boolean(),
    defaultPrice: z
      .number({ error: 'Vui lòng nhập đơn giá hợp lệ.' })
      .min(0, 'Đơn giá khám mặc định không được âm.'),
    displayOrder: z
      .number({ error: 'Vui lòng nhập thứ tự hiển thị hợp lệ.' })
      .int('Thứ tự hiển thị phải là số nguyên.')
      .min(1, 'Thứ tự hiển thị phải lớn hơn 0.')
      .max(32767, 'Thứ tự hiển thị tối đa 32767.'),
    isActive: z.boolean(),
  })
  .refine((data) => data.parentSpecialtyId === '' || data.isLeaf, {
    message: 'Chuyên khoa con bắt buộc phải là chuyên khoa lá.',
    path: ['isLeaf'],
  })
  .refine((data) => data.isLeaf || data.defaultPrice === 0, {
    message: 'Nhóm chuyên khoa cha không thực hiện khám lẻ nên đơn giá mặc định phải bằng 0.',
    path: ['defaultPrice'],
  })

export type UpsertSpecialtyFormValues = z.infer<typeof upsertSpecialtySchema>

export const updateSpecialtyPriceSchema = z.object({
  defaultPrice: z
    .number({ error: 'Vui lòng nhập đơn giá hợp lệ.' })
    .min(0, 'Đơn giá khám lẻ không được âm.'),
})

export type UpdateSpecialtyPriceFormValues = z.infer<typeof updateSpecialtyPriceSchema>

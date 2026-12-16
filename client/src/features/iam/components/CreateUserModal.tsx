import { zodResolver } from '@hookform/resolvers/zod'
import { Check, Eye, EyeOff } from 'lucide-react'
import { useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { extractApiErrorMessage } from '../../../shared/api/problemDetails'
import { Alert, Button, Input, Modal, useToast } from '../../../shared/components/ui'
import {
  KSK_ROLES,
  ROLE_LABELS,
  type KskRole,
} from '../../../shared/constants/domain'
import { cn } from '../../../shared/utils/cn'
import { useCreateUserMutation } from '../hooks'
import { createUserSchema, type CreateUserFormValues } from '../schemas'

export interface CreateUserModalProps {
  isOpen: boolean
  onClose: () => void
}

export function CreateUserModal({ isOpen, onClose }: CreateUserModalProps) {
  const toast = useToast()
  const createUserMutation = useCreateUserMutation()
  const [showPassword, setShowPassword] = useState(false)
  const [submitError, setSubmitError] = useState<string | null>(null)

  const {
    register,
    handleSubmit,
    setValue,
    reset,
    control,
    formState: { errors },
  } = useForm<CreateUserFormValues>({
    resolver: zodResolver(createUserSchema),
    defaultValues: {
      username: '',
      password: '',
      fullName: '',
      email: '',
      roles: ['SPECIALTY_DOCTOR'],
      isActive: true,
    },
  })

  const selectedRoles = useWatch({ control, name: 'roles' }) ?? []

  const handleClose = () => {
    setSubmitError(null)
    reset()
    onClose()
  }

  const toggleRole = (role: KskRole) => {
    const exists = selectedRoles.includes(role)
    const nextRoles = exists
      ? selectedRoles.filter((r) => r !== role)
      : [...selectedRoles, role]
    setValue('roles', nextRoles, { shouldValidate: true, shouldDirty: true })
  }

  const onSubmit = async (values: CreateUserFormValues) => {
    setSubmitError(null)
    try {
      const created = await createUserMutation.mutateAsync({
        username: values.username.trim(),
        password: values.password,
        fullName: values.fullName.trim(),
        email: values.email.trim() === '' ? null : values.email.trim(),
        roles: values.roles,
        isActive: values.isActive,
      })
      toast.success(
        `Đã tạo tài khoản "${created.username}" (${created.fullName}).`,
        'Tạo tài khoản thành công',
      )
      handleClose()
    } catch (err: unknown) {
      setSubmitError(extractApiErrorMessage(err, 'Không thể tạo tài khoản người dùng.'))
    }
  }

  return (
    <Modal
      isOpen={isOpen}
      onClose={handleClose}
      title="Tạo tài khoản người dùng mới"
      description="Mật khẩu được băm chuẩn Argon2id; có thể cấp đồng thời nhiều vai trò chuyên môn."
      size="lg"
      preventClose={createUserMutation.isPending}
      footer={
        <>
          <Button
            variant="outline"
            onClick={handleClose}
            disabled={createUserMutation.isPending}
          >
            Hủy bỏ
          </Button>
          <Button
            type="submit"
            form="create-user-form"
            variant="primary"
            isLoading={createUserMutation.isPending}
          >
            Tạo tài khoản
          </Button>
        </>
      }
    >
      <form id="create-user-form" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {submitError && (
          <Alert variant="error" title="Không thể tạo tài khoản">
            {submitError}
          </Alert>
        )}

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <Input
            id="cu-username"
            label="Tên đăng nhập"
            placeholder="Ví dụ: bs.noi02, letan02"
            required
            autoComplete="off"
            error={errors.username?.message}
            {...register('username')}
          />

          <Input
            id="cu-password"
            type={showPassword ? 'text' : 'password'}
            label="Mật khẩu khởi tạo"
            placeholder="Tối thiểu 8 ký tự"
            required
            autoComplete="new-password"
            error={errors.password?.message}
            rightElement={
              <button
                type="button"
                onClick={() => setShowPassword((prev) => !prev)}
                aria-label={showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
                className="rounded p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-700"
              >
                {showPassword ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
              </button>
            }
            {...register('password')}
          />

          <Input
            id="cu-fullname"
            label="Họ và tên người dùng"
            placeholder="Ví dụ: BS.CKI Nguyễn Văn A"
            required
            error={errors.fullName?.message}
            {...register('fullName')}
          />

          <Input
            id="cu-email"
            type="email"
            label="Địa chỉ Email (tùy chọn)"
            placeholder="Ví dụ: bs.a@ksk-angiang.vn"
            error={errors.email?.message}
            {...register('email')}
          />
        </div>

        <div className="space-y-1.5">
          <label className="block text-xs font-semibold text-slate-700">
            Phân quyền vai trò hệ thống (chọn 1 hoặc nhiều vai trò)
            <span className="ml-0.5 text-rose-600">*</span>
          </label>
          <div className="grid grid-cols-1 gap-2 sm:grid-cols-3">
            {KSK_ROLES.map((role) => {
              const checked = selectedRoles.includes(role)
              return (
                <button
                  key={role}
                  type="button"
                  onClick={() => toggleRole(role)}
                  className={cn(
                    'flex items-center justify-between gap-2 rounded-lg border px-3 py-2 text-left text-xs transition-colors',
                    checked
                      ? 'border-teal-600 bg-teal-50/80 font-semibold text-teal-900'
                      : 'border-slate-200 bg-white text-slate-700 hover:border-slate-300 hover:bg-slate-50',
                  )}
                >
                  <div className="min-w-0">
                    <p className="truncate">{ROLE_LABELS[role]}</p>
                    <p className="truncate font-mono text-[10px] text-slate-500">{role}</p>
                  </div>
                  <span
                    className={cn(
                      'flex h-4 w-4 shrink-0 items-center justify-center rounded border',
                      checked
                        ? 'border-teal-700 bg-teal-700 text-white'
                        : 'border-slate-300 bg-white',
                    )}
                  >
                    {checked && <Check className="h-3 w-3" />}
                  </span>
                </button>
              )
            })}
          </div>
          {errors.roles?.message && (
            <p className="text-xs font-medium text-rose-600">{errors.roles.message}</p>
          )}
        </div>

        <label className="flex items-center gap-2.5 rounded-lg border border-slate-200 bg-slate-50 px-3.5 py-2.5 text-xs font-medium text-slate-800">
          <input
            type="checkbox"
            className="h-4 w-4 rounded border-slate-300 text-teal-700 focus:ring-teal-600"
            {...register('isActive')}
          />
          <span>Kích hoạt tài khoản ngay sau khi tạo</span>
        </label>
      </form>
    </Modal>
  )
}

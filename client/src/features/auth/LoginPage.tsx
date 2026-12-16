import { zodResolver } from '@hookform/resolvers/zod'
import { Eye, EyeOff, Lock, ShieldCheck, Stethoscope, User } from 'lucide-react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '../../app/useAuth'
import { extractApiErrorMessage } from '../../shared/api/problemDetails'
import { Alert, Button, Input, useToast } from '../../shared/components/ui'
import { loginSchema, type LoginFormValues } from './schemas'

interface LocationState {
  from?: string
}

export function LoginPage() {
  const { isAuthenticated, isInitializing, login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const toast = useToast()

  const [showPassword, setShowPassword] = useState(false)
  const [serverError, setServerError] = useState<string | null>(null)

  const state = location.state as LocationState | null
  const redirectPath = state?.from && state.from !== '/login' ? state.from : '/'

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<LoginFormValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: {
      username: '',
      password: '',
    },
  })

  if (!isInitializing && isAuthenticated) {
    return <Navigate to={redirectPath} replace />
  }

  const onSubmit = async (values: LoginFormValues) => {
    setServerError(null)
    try {
      const loggedInUser = await login(values)
      toast.success(`Xin chào ${loggedInUser.fullName}!`, 'Đăng nhập thành công')
      navigate(redirectPath, { replace: true })
    } catch (err: unknown) {
      setServerError(
        extractApiErrorMessage(
          err,
          'Đăng nhập không thành công. Vui lòng kiểm tra tên đăng nhập và mật khẩu.',
        ),
      )
    }
  }

  return (
    <div className="flex min-h-screen flex-col justify-center bg-slate-50 px-4 py-8 sm:px-6 lg:px-8">
      <div className="mx-auto w-full max-w-md">
        <div className="mb-6 flex flex-col items-center text-center">
          <div className="flex h-12 w-12 items-center justify-center rounded-2xl bg-teal-700 text-white shadow-md">
            <Stethoscope className="h-6 w-6" />
          </div>
          <h1 className="mt-4 text-xl font-bold tracking-tight text-slate-900">
            Hệ thống Quản lý Khám Sức Khỏe
          </h1>
          <p className="mt-1 text-xs font-medium text-teal-800">
            Chuẩn pháp lý Thông tư 32/2023/TT-BYT &amp; Thông tư 25/2026/TT-BYT
          </p>
        </div>

        <div className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm sm:p-7">
          <div className="mb-5 border-b border-slate-100 pb-4">
            <h2 className="text-base font-semibold text-slate-900">Đăng nhập phiên làm việc</h2>
            <p className="mt-0.5 text-xs text-slate-500">
              Sử dụng tài khoản nội bộ được cấp quyền theo vị trí chuyên môn.
            </p>
          </div>

          {serverError && (
            <Alert variant="error" title="Xác thực không thành công" className="mb-4">
              {serverError}
            </Alert>
          )}

          <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
            <Input
              id="username"
              label="Tên đăng nhập"
              placeholder="Ví dụ: admin, bs.noi01, letan01..."
              autoComplete="username"
              autoFocus
              required
              leftElement={<User className="h-4 w-4" />}
              error={errors.username?.message}
              {...register('username')}
            />

            <Input
              id="password"
              type={showPassword ? 'text' : 'password'}
              label="Mật khẩu"
              placeholder="Nhập mật khẩu"
              autoComplete="current-password"
              required
              leftElement={<Lock className="h-4 w-4" />}
              rightElement={
                <button
                  type="button"
                  onClick={() => setShowPassword((prev) => !prev)}
                  aria-label={showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
                  className="rounded-md p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-700 focus:outline-none"
                >
                  {showPassword ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
                </button>
              }
              error={errors.password?.message}
              {...register('password')}
            />

            <Button
              type="submit"
              variant="primary"
              size="lg"
              isLoading={isSubmitting}
              className="mt-2 w-full"
            >
              Đăng nhập hệ thống
            </Button>
          </form>

          <div className="mt-5 flex items-center gap-2 rounded-lg bg-slate-50 px-3 py-2.5 text-xs text-slate-500">
            <ShieldCheck className="h-4 w-4 shrink-0 text-teal-700" />
            <span>Bảo mật xác thực Argon2id &amp; phân quyền 2 lớp RBAC + GPHN chuyên khoa.</span>
          </div>
        </div>
      </div>
    </div>
  )
}

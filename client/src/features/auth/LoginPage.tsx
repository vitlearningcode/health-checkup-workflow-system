import { zodResolver } from '@hookform/resolvers/zod'
import { Eye, EyeOff, Lock, User } from 'lucide-react'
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
    <div className="flex min-h-screen flex-col justify-center bg-[#F6F7F9] px-4 py-8 sm:px-6">
      <div className="mx-auto w-full max-w-[400px]">
        <div className="mb-5 flex items-center gap-3">
          <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-md bg-[#0F766E] text-white">
            <svg aria-hidden="true" viewBox="0 0 20 20" className="h-4.5 w-4.5 fill-current">
              <rect x="8.25" y="3.5" width="3.5" height="13" rx="0.9" />
              <rect x="3.5" y="8.25" width="13" height="3.5" rx="0.9" />
            </svg>
          </div>
          <div>
            <h1 className="text-base font-bold tracking-tight text-slate-900">
              HealthCheck KSK
            </h1>
            <p className="font-mono text-xs text-slate-600">
              TT 32/2023/TT-BYT · TT 25/2026/TT-BYT
            </p>
          </div>
        </div>

        <div className="rounded-md border border-[#E2E8F0] bg-white">
          <div className="border-b border-[#E2E8F0] px-5 py-3.5">
            <h2 className="text-[15px] font-bold text-slate-900">Đăng nhập trạm làm việc</h2>
            <p className="mt-0.5 text-xs text-pretty text-slate-600">
              Xác thực tài khoản nội bộ theo vị trí chuyên môn được phân công.
            </p>
          </div>

          <div className="p-5">
            {serverError && (
              <Alert variant="error" title="Xác thực không thành công" className="mb-4">
                {serverError}
              </Alert>
            )}

            <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-3.5">
              <Input
                id="username"
                label="Tên đăng nhập"
                placeholder="VD: admin, bs.noi01, letan01..."
                autoComplete="username"
                autoFocus
                required
                leftElement={<User className="h-3.5 w-3.5" />}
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
                leftElement={<Lock className="h-3.5 w-3.5" />}
                rightElement={
                  <button
                    type="button"
                    onClick={() => setShowPassword((prev) => !prev)}
                    aria-label={showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
                    className="rounded-sm p-1 text-slate-500 hover:bg-slate-100 hover:text-slate-700 focus:outline-none"
                  >
                    {showPassword ? (
                      <EyeOff className="h-3.5 w-3.5" />
                    ) : (
                      <Eye className="h-3.5 w-3.5" />
                    )}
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
                className="mt-1 w-full"
              >
                Đăng nhập hệ thống
              </Button>
            </form>
          </div>

          <div className="border-t border-[#E2E8F0] bg-[#FAFBFC] px-5 py-2.5 text-xs text-slate-600">
            Xác thực bảo mật · Phân quyền theo vai trò &amp; giấy phép hành nghề
          </div>
        </div>
      </div>
    </div>
  )
}

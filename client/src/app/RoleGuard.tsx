import { ShieldAlert } from 'lucide-react'
import type { ReactNode } from 'react'
import { Navigate, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { Button, Card, CardContent, PageLoader } from '../shared/components/ui'
import { getRoleLabel, type KskRole } from '../shared/constants/domain'
import { useAuth } from './useAuth'

export function RequireAuth() {
  const { isAuthenticated, isInitializing } = useAuth()
  const location = useLocation()

  if (isInitializing) {
    return (
      <div className="flex min-h-screen items-center justify-center bg-[#F6F7F9] p-6">
        <div className="w-full max-w-md">
          <PageLoader message="Đang xác thực phiên làm việc..." />
        </div>
      </div>
    )
  }

  if (!isAuthenticated) {
    return <Navigate to="/login" state={{ from: location.pathname }} replace />
  }

  return <Outlet />
}

export function RoleGuard({
  allowedRoles,
  children,
}: {
  allowedRoles: readonly KskRole[]
  children?: ReactNode
}) {
  const { hasAnyRole } = useAuth()
  const navigate = useNavigate()

  if (!hasAnyRole(allowedRoles)) {
    const requiredText = allowedRoles.map((r) => getRoleLabel(r)).join(', ')
    return (
      <div className="mx-auto max-w-lg py-10">
        <Card>
          <CardContent className="flex flex-col items-center gap-3 py-8 text-center">
            <div className="flex h-11 w-11 items-center justify-center rounded-md border border-red-200 bg-red-50 text-red-600">
              <ShieldAlert className="h-5 w-5" />
            </div>
            <h2 className="text-base font-semibold text-slate-900">
              Không có quyền truy cập khu vực này
            </h2>
            <p className="text-xs leading-relaxed text-slate-600">
              Chức năng này chỉ dành cho tài khoản có vai trò:{' '}
              <span className="font-semibold text-slate-800">{requiredText}</span>.
            </p>
            <Button variant="primary" size="sm" onClick={() => navigate('/')}>
              Quay về Trang chủ
            </Button>
          </CardContent>
        </Card>
      </div>
    )
  }

  return children ? <>{children}</> : <Outlet />
}

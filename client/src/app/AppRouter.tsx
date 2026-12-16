import { Navigate, Route, Routes } from 'react-router-dom'
import { LoginPage } from '../features/auth/LoginPage'
import { Card, CardContent } from '../shared/components/ui'
import { AppLayout } from './AppLayout'
import { HomePage } from './HomePage'
import { RequireAuth, RoleGuard } from './RoleGuard'

function UpcomingModulePlaceholder({ title }: { title: string }) {
  return (
    <Card>
      <CardContent className="py-10 text-center">
        <h2 className="text-base font-semibold text-slate-900">{title}</h2>
        <p className="mt-1 text-xs text-slate-500">
          Màn hình đang được kết nối trong lộ trình triển khai giao diện.
        </p>
      </CardContent>
    </Card>
  )
}

export function AppRouter() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />

      <Route element={<RequireAuth />}>
        <Route element={<AppLayout />}>
          <Route index element={<HomePage />} />

          <Route element={<RoleGuard allowedRoles={['ADMIN']} />}>
            <Route
              path="/admin/users"
              element={<UpcomingModulePlaceholder title="Quản lý Tài khoản Người dùng" />}
            />
            <Route
              path="/admin/practitioners"
              element={<UpcomingModulePlaceholder title="Nhân sự Hành nghề & Phân công Chuyên khoa" />}
            />
          </Route>

          <Route
            path="/catalog/specialties"
            element={<UpcomingModulePlaceholder title="Chuyên khoa 2 tầng & Định giá Khám lẻ" />}
          />
          <Route
            path="/catalog/diagnostic-services"
            element={<UpcomingModulePlaceholder title="Danh mục & Định giá Dịch vụ Cận lâm sàng" />}
          />
          <Route
            path="/catalog/templates"
            element={<UpcomingModulePlaceholder title="Phiên bản Biểu mẫu & Tham số Lâm sàng" />}
          />
          <Route
            path="/catalog/templates/:id"
            element={<UpcomingModulePlaceholder title="Chi tiết Phiên bản Biểu mẫu & Tham số" />}
          />
          <Route
            path="/catalog/service-packages"
            element={<UpcomingModulePlaceholder title="Quản lý Gói khám Dịch vụ" />}
          />
          <Route
            path="/catalog/service-packages/:id"
            element={<UpcomingModulePlaceholder title="Chi tiết Gói khám Dịch vụ" />}
          />
        </Route>
      </Route>

      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}

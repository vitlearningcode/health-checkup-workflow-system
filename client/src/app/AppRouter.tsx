import { Navigate, Route, Routes } from 'react-router-dom'
import { LoginPage } from '../features/auth/LoginPage'
import { ServicePackageDetailPage } from '../features/catalog/ServicePackageDetailPage'
import { ServicePackagesPage } from '../features/catalog/ServicePackagesPage'
import { TemplateDetailPage } from '../features/catalog/TemplateDetailPage'
import { TemplatesPage } from '../features/catalog/TemplatesPage'
import { DiagnosticServicesPage } from '../features/diagnostics/DiagnosticServicesPage'
import { PractitionersPage } from '../features/iam/PractitionersPage'
import { SpecialtiesPage } from '../features/iam/SpecialtiesPage'
import { UsersPage } from '../features/iam/UsersPage'
import { AppLayout } from './AppLayout'
import { HomePage } from './HomePage'
import { RequireAuth, RoleGuard } from './RoleGuard'

export function AppRouter() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />

      <Route element={<RequireAuth />}>
        <Route element={<AppLayout />}>
          <Route index element={<HomePage />} />

          <Route element={<RoleGuard allowedRoles={['ADMIN']} />}>
            <Route path="/admin/users" element={<UsersPage />} />
            <Route path="/admin/practitioners" element={<PractitionersPage />} />
          </Route>

          <Route path="/catalog/specialties" element={<SpecialtiesPage />} />
          <Route
            path="/catalog/diagnostic-services"
            element={<DiagnosticServicesPage />}
          />
          <Route path="/catalog/templates" element={<TemplatesPage />} />
          <Route path="/catalog/templates/:id" element={<TemplateDetailPage />} />
          <Route path="/catalog/service-packages" element={<ServicePackagesPage />} />
          <Route
            path="/catalog/service-packages/:id"
            element={<ServicePackageDetailPage />}
          />
        </Route>
      </Route>

      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}

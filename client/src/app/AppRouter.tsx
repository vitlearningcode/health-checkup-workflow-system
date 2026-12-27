import { Suspense, lazy } from 'react'
import { Navigate, Route, Routes } from 'react-router-dom'
import { LoginPage } from '../features/auth/LoginPage'
import { PageLoader } from '../shared/components/ui'
import {
  CLINICAL_STATION_ALLOWED_ROLES,
  CONCLUSIONS_ALLOWED_ROLES,
  DASHBOARD_ALLOWED_ROLES,
  DIAGNOSTIC_QUEUE_ALLOWED_ROLES,
  PATIENT_HISTORY_ALLOWED_ROLES,
  VITALS_ALLOWED_ROLES,
} from '../shared/constants/domain'
import { AppLayout } from './AppLayout'
import { HomePage } from './HomePage'
import { RequireAuth, RoleGuard } from './RoleGuard'

const UsersPage = lazy(() =>
  import('../features/iam/UsersPage').then((m) => ({ default: m.UsersPage })),
)
const PractitionersPage = lazy(() =>
  import('../features/iam/PractitionersPage').then((m) => ({
    default: m.PractitionersPage,
  })),
)
const SpecialtiesPage = lazy(() =>
  import('../features/iam/SpecialtiesPage').then((m) => ({
    default: m.SpecialtiesPage,
  })),
)
const DiagnosticServicesPage = lazy(() =>
  import('../features/diagnostics/DiagnosticServicesPage').then((m) => ({
    default: m.DiagnosticServicesPage,
  })),
)
const TemplatesPage = lazy(() =>
  import('../features/catalog/TemplatesPage').then((m) => ({
    default: m.TemplatesPage,
  })),
)
const TemplateDetailPage = lazy(() =>
  import('../features/catalog/TemplateDetailPage').then((m) => ({
    default: m.TemplateDetailPage,
  })),
)
const ServicePackagesPage = lazy(() =>
  import('../features/catalog/ServicePackagesPage').then((m) => ({
    default: m.ServicePackagesPage,
  })),
)
const ServicePackageDetailPage = lazy(() =>
  import('../features/catalog/ServicePackageDetailPage').then((m) => ({
    default: m.ServicePackageDetailPage,
  })),
)
const ReceptionPage = lazy(() =>
  import('../features/reception/ReceptionPage').then((m) => ({
    default: m.ReceptionPage,
  })),
)
const IndividualReceptionPage = lazy(() =>
  import('../features/reception/IndividualReceptionPage').then((m) => ({
    default: m.IndividualReceptionPage,
  })),
)
const ExamCaseDetailPage = lazy(() =>
  import('../features/reception/ExamCaseDetailPage').then((m) => ({
    default: m.ExamCaseDetailPage,
  })),
)
const BillingPage = lazy(() =>
  import('../features/billing/BillingPage').then((m) => ({
    default: m.BillingPage,
  })),
)
const CorporateContractsPage = lazy(() =>
  import('../features/corporate/CorporateContractsPage').then((m) => ({
    default: m.CorporateContractsPage,
  })),
)
const CorporateContractDetailPage = lazy(() =>
  import('../features/corporate/CorporateContractDetailPage').then((m) => ({
    default: m.CorporateContractDetailPage,
  })),
)
const VitalsPage = lazy(() =>
  import('../features/vitals/VitalsPage').then((m) => ({
    default: m.VitalsPage,
  })),
)
const ClinicalStationsPage = lazy(() =>
  import('../features/clinical/ClinicalStationsPage').then((m) => ({
    default: m.ClinicalStationsPage,
  })),
)
const DiagnosticOrdersPage = lazy(() =>
  import('../features/diagnostics-worklist/DiagnosticOrdersPage').then((m) => ({
    default: m.DiagnosticOrdersPage,
  })),
)
const ClinicalStationExamPage = lazy(() =>
  import('../features/clinical/ClinicalStationExamPage').then((m) => ({
    default: m.ClinicalStationExamPage,
  })),
)
const InternalMedicineBatchPage = lazy(() =>
  import('../features/clinical/InternalMedicineBatchPage').then((m) => ({
    default: m.InternalMedicineBatchPage,
  })),
)
const ConclusionsQueuePage = lazy(() =>
  import('../features/conclusions/ConclusionsQueuePage').then((m) => ({
    default: m.ConclusionsQueuePage,
  })),
)
const ConclusionReviewPage = lazy(() =>
  import('../features/conclusions/ConclusionReviewPage').then((m) => ({
    default: m.ConclusionReviewPage,
  })),
)
const PatientExamHistoryPage = lazy(() =>
  import('../features/patients-history/PatientExamHistoryPage').then((m) => ({
    default: m.PatientExamHistoryPage,
  })),
)
const DashboardPage = lazy(() =>
  import('../features/dashboard/DashboardPage').then((m) => ({
    default: m.DashboardPage,
  })),
)

export function AppRouter() {
  return (
    <Suspense fallback={<PageLoader message="Đang tải màn hình nghiệp vụ..." />}>
      <Routes>
        <Route path="/login" element={<LoginPage />} />

        <Route element={<RequireAuth />}>
          <Route element={<AppLayout />}>
            <Route index element={<HomePage />} />

            <Route element={<RoleGuard allowedRoles={['ADMIN']} />}>
              <Route path="/admin/users" element={<UsersPage />} />
              <Route path="/admin/practitioners" element={<PractitionersPage />} />
            </Route>

            <Route element={<RoleGuard allowedRoles={['RECEPTIONIST', 'ADMIN']} />}>
              <Route path="/reception" element={<ReceptionPage />} />
              <Route path="/reception/new" element={<IndividualReceptionPage />} />
              <Route path="/reception/cases/:id" element={<ExamCaseDetailPage />} />
              <Route path="/corporate-contracts" element={<CorporateContractsPage />} />
              <Route
                path="/corporate-contracts/:id"
                element={<CorporateContractDetailPage />}
              />
            </Route>

            <Route element={<RoleGuard allowedRoles={['CASHIER', 'ADMIN']} />}>
              <Route path="/billing" element={<BillingPage />} />
            </Route>

            <Route element={<RoleGuard allowedRoles={VITALS_ALLOWED_ROLES} />}>
              <Route path="/vitals" element={<VitalsPage />} />
            </Route>

            <Route element={<RoleGuard allowedRoles={CLINICAL_STATION_ALLOWED_ROLES} />}>
              <Route path="/clinical-stations" element={<ClinicalStationsPage />} />
              <Route
                path="/clinical-stations/:caseId/stations/:stationId"
                element={<ClinicalStationExamPage />}
              />
              <Route
                path="/clinical-stations/:caseId/internal-medicine"
                element={<InternalMedicineBatchPage />}
              />
            </Route>

            <Route element={<RoleGuard allowedRoles={DIAGNOSTIC_QUEUE_ALLOWED_ROLES} />}>
              <Route path="/diagnostics" element={<DiagnosticOrdersPage />} />
            </Route>

            <Route element={<RoleGuard allowedRoles={CONCLUSIONS_ALLOWED_ROLES} />}>
              <Route path="/conclusions" element={<ConclusionsQueuePage />} />
              <Route path="/conclusions/:caseId" element={<ConclusionReviewPage />} />
            </Route>

            <Route element={<RoleGuard allowedRoles={PATIENT_HISTORY_ALLOWED_ROLES} />}>
              <Route path="/patients/:patientId/history" element={<PatientExamHistoryPage />} />
            </Route>

            <Route element={<RoleGuard allowedRoles={DASHBOARD_ALLOWED_ROLES} />}>
              <Route path="/dashboard" element={<DashboardPage />} />
            </Route>

            <Route path="/catalog/specialties" element={<SpecialtiesPage />} />
            <Route
              path="/catalog/diagnostic-services"
              element={<DiagnosticServicesPage />}
            />
            <Route path="/catalog/templates" element={<TemplatesPage />} />
            <Route path="/catalog/templates/:id" element={<TemplateDetailPage />} />
            <Route
              path="/catalog/service-packages"
              element={<ServicePackagesPage />}
            />
            <Route
              path="/catalog/service-packages/:id"
              element={<ServicePackageDetailPage />}
            />
          </Route>
        </Route>

        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </Suspense>
  )
}

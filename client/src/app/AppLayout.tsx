import {
  Activity,
  BarChart3,
  Building2,
  ChevronRight,
  ClipboardCheck,
  ClipboardPlus,
  FileText,
  FlaskConical,
  LayoutGrid,
  ListTree,
  LogOut,
  Menu,
  Microscope,
  Package,
  ReceiptText,
  ShieldCheck,
  Stethoscope,
  UserCheck,
  Users,
  X,
} from 'lucide-react'
import { Fragment, useMemo, useState, type ReactNode } from 'react'
import { Link, NavLink, Outlet, useLocation, useMatch } from 'react-router-dom'
import {
  useServicePackageDetailQuery,
  useTemplateDetailQuery,
} from '../features/catalog/hooks'
import { useCorporateContractDetailQuery } from '../features/corporate/hooks'
import { useExamCaseDetailQuery, usePatientDetailQuery } from '../features/reception/hooks'
import { Badge } from '../shared/components/ui'
import {
  CLINICAL_STATION_ALLOWED_ROLES,
  CONCLUSIONS_ALLOWED_ROLES,
  DASHBOARD_ALLOWED_ROLES,
  DIAGNOSTIC_QUEUE_ALLOWED_ROLES,
  VITALS_ALLOWED_ROLES,
  getRoleLabel,
  type KskRole,
} from '../shared/constants/domain'
import { cn } from '../shared/utils/cn'
import { useAuth } from './useAuth'

interface NavItem {
  to: string
  label: string
  icon: ReactNode
  end?: boolean
  allowedRoles?: readonly KskRole[]
}

interface NavGroup {
  title?: string
  adminOnly?: boolean
  items: NavItem[]
}

interface BreadcrumbItem {
  label: string
  to?: string
  mono?: boolean
}

const NAV_GROUPS: NavGroup[] = [
  {
    items: [
      {
        to: '/',
        label: 'Tổng quan & Hồ sơ',
        icon: <LayoutGrid className="h-4 w-4" />,
        end: true,
      },
    ],
  },
  {
    title: 'VẬN HÀNH KSK',
    items: [
      {
        to: '/reception',
        label: 'Tiếp nhận & Hồ sơ',
        icon: <ClipboardPlus className="h-4 w-4" />,
        allowedRoles: ['RECEPTIONIST', 'ADMIN'],
      },
      {
        to: '/billing',
        label: 'Thanh toán đầu vào',
        icon: <ReceiptText className="h-4 w-4" />,
        allowedRoles: ['CASHIER', 'ADMIN'],
      },
      {
        to: '/corporate-contracts',
        label: 'Khám đoàn & Check-in',
        icon: <Building2 className="h-4 w-4" />,
        allowedRoles: ['RECEPTIONIST', 'ADMIN'],
      },
      {
        to: '/vitals',
        label: 'Đo sinh hiệu',
        icon: <Activity className="h-4 w-4" />,
        allowedRoles: VITALS_ALLOWED_ROLES,
      },
      {
        to: '/clinical-stations',
        label: 'Khám chuyên khoa',
        icon: <Stethoscope className="h-4 w-4" />,
        allowedRoles: CLINICAL_STATION_ALLOWED_ROLES,
      },
      {
        to: '/diagnostics',
        label: 'Cận lâm sàng',
        icon: <Microscope className="h-4 w-4" />,
        allowedRoles: DIAGNOSTIC_QUEUE_ALLOWED_ROLES,
      },
      {
        to: '/conclusions',
        label: 'Bác sĩ Kết luận',
        icon: <ClipboardCheck className="h-4 w-4" />,
        allowedRoles: CONCLUSIONS_ALLOWED_ROLES,
      },
    ],
  },
  {
    title: 'DANH MỤC & ĐỊNH GIÁ',
    items: [
      {
        to: '/catalog/specialties',
        label: 'Chuyên khoa & Giá lẻ',
        icon: <ListTree className="h-4 w-4" />,
      },
      {
        to: '/catalog/diagnostic-services',
        label: 'Danh mục CLS',
        icon: <FlaskConical className="h-4 w-4" />,
      },
      {
        to: '/catalog/templates',
        label: 'Biểu mẫu & Tham số',
        icon: <FileText className="h-4 w-4" />,
      },
      {
        to: '/catalog/service-packages',
        label: 'Gói khám dịch vụ',
        icon: <Package className="h-4 w-4" />,
      },
    ],
  },
  {
    title: 'QUẢN TRỊ',
    items: [
      {
        to: '/dashboard',
        label: 'Tổng quan vận hành',
        icon: <BarChart3 className="h-4 w-4" />,
        allowedRoles: DASHBOARD_ALLOWED_ROLES,
      },
      {
        to: '/admin/users',
        label: 'Tài khoản',
        icon: <Users className="h-4 w-4" />,
        allowedRoles: ['ADMIN'],
      },
      {
        to: '/admin/practitioners',
        label: 'Nhân sự hành nghề',
        icon: <UserCheck className="h-4 w-4" />,
        allowedRoles: ['ADMIN'],
      },
    ],
  },
]

function MedicalCrossMark() {
  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 20 20"
      className="h-4 w-4 fill-current"
    >
      <rect x="8.25" y="3.5" width="3.5" height="13" rx="0.9" />
      <rect x="3.5" y="8.25" width="13" height="3.5" rx="0.9" />
    </svg>
  )
}

export function AppLayout() {
  const { user, roles, practitioner, isAdmin, hasAnyRole, logout } = useAuth()
  const [mobileOpen, setMobileOpen] = useState(false)
  const location = useLocation()

  const templateMatch = useMatch('/catalog/templates/:id')
  const packageMatch = useMatch('/catalog/service-packages/:id')
  const examCaseMatch = useMatch('/reception/cases/:id')
  const contractMatch = useMatch('/corporate-contracts/:id')
  const clinicalStationMatch = useMatch('/clinical-stations/:caseId/stations/:stationId')
  const internalMedicineMatch = useMatch('/clinical-stations/:caseId/internal-medicine')
  const conclusionReviewMatch = useMatch('/conclusions/:caseId')
  const patientHistoryMatch = useMatch('/patients/:patientId/history')

  const templateDetailQuery = useTemplateDetailQuery(templateMatch?.params.id)
  const packageDetailQuery = useServicePackageDetailQuery(packageMatch?.params.id)
  const examCaseDetailQuery = useExamCaseDetailQuery(
    examCaseMatch?.params.id ?? conclusionReviewMatch?.params.caseId,
  )
  const contractDetailQuery = useCorporateContractDetailQuery(contractMatch?.params.id)
  const patientDetailQuery = usePatientDetailQuery(patientHistoryMatch?.params.patientId)

  const visibleGroups = NAV_GROUPS.filter((group) => !group.adminOnly || isAdmin)
    .map((group) => ({
      ...group,
      items: group.items.filter(
        (item) => !item.allowedRoles || hasAnyRole(item.allowedRoles),
      ),
    }))
    .filter((group) => group.items.length > 0)
  const primaryRoleCode = roles[0] ?? 'USER'
  const primaryRoleLabel = roles.length > 0 ? getRoleLabel(roles[0]) : 'Người dùng'

  const breadcrumbs = useMemo<BreadcrumbItem[]>(() => {
    const path = location.pathname

    if (examCaseMatch) {
      const c = examCaseDetailQuery.data
      return [
        { label: 'Vận hành KSK' },
        { label: 'Tiếp nhận & Hồ sơ', to: '/reception' },
        {
          label: c ? c.caseCode : 'Chi tiết hồ sơ',
          mono: Boolean(c),
        },
      ]
    }

    if (contractMatch) {
      const cc = contractDetailQuery.data
      return [
        { label: 'Vận hành KSK' },
        { label: 'Khám đoàn & Check-in', to: '/corporate-contracts' },
        {
          label: cc ? cc.contractCode : 'Chi tiết hợp đồng',
          mono: Boolean(cc),
        },
      ]
    }

    if (clinicalStationMatch) {
      return [
        { label: 'Vận hành KSK' },
        { label: 'Khám chuyên khoa', to: '/clinical-stations' },
        { label: 'Khám trạm chuyên khoa' },
      ]
    }

    if (internalMedicineMatch) {
      return [
        { label: 'Vận hành KSK' },
        { label: 'Khám chuyên khoa', to: '/clinical-stations' },
        { label: 'Khám gom Nội khoa (a–h)' },
      ]
    }

    if (conclusionReviewMatch) {
      const c = examCaseDetailQuery.data
      return [
        { label: 'Vận hành KSK' },
        { label: 'Bác sĩ Kết luận', to: '/conclusions' },
        {
          label: c ? c.caseCode : 'Rà soát hồ sơ',
          mono: Boolean(c),
        },
      ]
    }

    if (patientHistoryMatch) {
      const p = patientDetailQuery.data
      return [
        { label: 'Vận hành KSK' },
        { label: 'Lịch sử KSK bệnh nhân' },
        {
          label: p ? p.fullName : 'Chi tiết lịch sử',
        },
      ]
    }

    if (templateMatch) {
      const tpl = templateDetailQuery.data
      return [
        { label: 'Danh mục' },
        { label: 'Biểu mẫu & Tham số', to: '/catalog/templates' },
        {
          label: tpl ? `${tpl.formCode} (v${tpl.versionNo})` : 'Chi tiết biểu mẫu',
          mono: Boolean(tpl),
        },
      ]
    }

    if (packageMatch) {
      const pkg = packageDetailQuery.data
      return [
        { label: 'Danh mục' },
        { label: 'Gói khám dịch vụ', to: '/catalog/service-packages' },
        {
          label: pkg ? pkg.packageCode : 'Chi tiết gói khám',
          mono: Boolean(pkg),
        },
      ]
    }

    switch (path) {
      case '/reception':
        return [{ label: 'Vận hành KSK' }, { label: 'Tiếp nhận & Hồ sơ' }]
      case '/reception/new':
        return [
          { label: 'Vận hành KSK' },
          { label: 'Tiếp nhận & Hồ sơ', to: '/reception' },
          { label: 'Tiếp nhận cá nhân mới' },
        ]
      case '/billing':
        return [{ label: 'Vận hành KSK' }, { label: 'Thanh toán đầu vào' }]
      case '/corporate-contracts':
        return [{ label: 'Vận hành KSK' }, { label: 'Khám đoàn & Check-in' }]
      case '/vitals':
        return [{ label: 'Vận hành KSK' }, { label: 'Đo sinh hiệu' }]
      case '/clinical-stations':
        return [{ label: 'Vận hành KSK' }, { label: 'Khám chuyên khoa' }]
      case '/diagnostics':
        return [{ label: 'Vận hành KSK' }, { label: 'Cận lâm sàng' }]
      case '/conclusions':
        return [{ label: 'Vận hành KSK' }, { label: 'Bác sĩ Kết luận' }]
      case '/dashboard':
        return [{ label: 'Quản trị' }, { label: 'Tổng quan vận hành' }]
      case '/catalog/specialties':
        return [{ label: 'Danh mục' }, { label: 'Chuyên khoa & Giá lẻ' }]
      case '/catalog/diagnostic-services':
        return [{ label: 'Danh mục' }, { label: 'Danh mục CLS' }]
      case '/catalog/templates':
        return [{ label: 'Danh mục' }, { label: 'Biểu mẫu & Tham số' }]
      case '/catalog/service-packages':
        return [{ label: 'Danh mục' }, { label: 'Gói khám dịch vụ' }]
      case '/admin/users':
        return [{ label: 'Quản trị' }, { label: 'Tài khoản' }]
      case '/admin/practitioners':
        return [{ label: 'Quản trị' }, { label: 'Nhân sự hành nghề' }]
      default:
        return [{ label: 'Phiên làm việc' }, { label: 'Tổng quan & Hồ sơ' }]
    }
  }, [
    location.pathname,
    examCaseMatch,
    examCaseDetailQuery.data,
    contractMatch,
    contractDetailQuery.data,
    clinicalStationMatch,
    internalMedicineMatch,
    conclusionReviewMatch,
    patientHistoryMatch,
    patientDetailQuery.data,
    templateMatch,
    templateDetailQuery.data,
    packageMatch,
    packageDetailQuery.data,
  ])

  const renderSidebarContent = () => (
    <div className="flex h-full flex-col border-r border-[#E2E8F0] bg-[#FAFBFC] text-slate-800">
      {/* Brand header — aligned to 52px Topbar */}
      <Link
        to="/"
        onClick={() => setMobileOpen(false)}
        className="flex h-[52px] shrink-0 items-center gap-2.5 border-b border-[#E2E8F0] px-4"
      >
        <div className="flex h-7.5 w-7.5 shrink-0 items-center justify-center rounded-md bg-[#0F766E] text-white">
          <MedicalCrossMark />
        </div>
        <div className="min-w-0 flex-1">
          <p className="truncate text-[13.5px] leading-tight font-bold tracking-tight text-slate-900">
            HealthCheck KSK
          </p>
          <p className="truncate font-mono text-[10.5px] font-medium text-slate-500">
            TT 25/2026/TT-BYT
          </p>
        </div>
      </Link>

      {/* Navigation groups */}
      <nav className="flex-1 space-y-5 overflow-y-auto px-2.5 py-3.5">
        {visibleGroups.map((group, idx) => (
          <div key={group.title ?? `group-${idx}`}>
            {group.title && (
              <div className="mb-1.5 flex items-center justify-between px-2.5">
                <p className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
                  {group.title}
                </p>
                {!isAdmin && group.title === 'DANH MỤC & ĐỊNH GIÁ' && (
                  <span className="font-mono text-[10px] text-slate-400">CHỈ ĐỌC</span>
                )}
              </div>
            )}
            <ul className="space-y-0.5">
              {group.items.map((item) => (
                <li key={item.to}>
                  <NavLink
                    to={item.to}
                    end={item.end}
                    onClick={() => setMobileOpen(false)}
                    className={({ isActive }) =>
                      cn(
                        'relative flex items-center gap-2.5 rounded-md px-3 py-2 text-[13px] transition-colors',
                        isActive
                          ? 'bg-[#F0FDFA] font-semibold text-[#0F766E] before:absolute before:inset-y-1 before:left-0 before:w-[2px] before:rounded-r before:bg-[#0F766E]'
                          : 'font-medium text-slate-600 hover:bg-slate-200/55 hover:text-slate-900',
                      )
                    }
                  >
                    <span className="shrink-0">{item.icon}</span>
                    <span className="truncate">{item.label}</span>
                  </NavLink>
                </li>
              ))}
            </ul>
          </div>
        ))}
      </nav>

      {/* Compact user identity & sign-out at sidebar bottom */}
      <div className="border-t border-[#E2E8F0] bg-[#FAFBFC] px-3 py-2.5">
        <div className="flex items-center gap-2.5">
          <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-md border border-[#E2E8F0] bg-white text-[#0F766E]">
            <ShieldCheck className="h-4 w-4" />
          </div>
          <div className="min-w-0 flex-1">
            <p className="truncate text-[12.5px] leading-tight font-semibold text-slate-900">
              {user?.fullName}
            </p>
            <p className="truncate font-mono text-[10.5px] font-medium text-slate-500 uppercase">
              {primaryRoleCode}
              {roles.length > 1 ? ` +${roles.length - 1}` : ''}
            </p>
          </div>
          <button
            type="button"
            onClick={logout}
            title="Đăng xuất phiên làm việc"
            aria-label="Đăng xuất"
            className="rounded-md p-1.5 text-slate-500 transition-colors hover:bg-slate-200/70 hover:text-slate-900"
          >
            <LogOut className="h-4 w-4" />
          </button>
        </div>
      </div>
    </div>
  )

  return (
    <div className="flex min-h-screen bg-[#F6F7F9]">
      {/* Desktop Sidebar (240px) */}
      <aside className="hidden w-60 shrink-0 lg:fixed lg:inset-y-0 lg:z-30 lg:flex lg:flex-col">
        {renderSidebarContent()}
      </aside>

      {/* Mobile Sidebar Overlay */}
      {mobileOpen && (
        <div className="fixed inset-0 z-50 flex lg:hidden">
          <div
            aria-hidden="true"
            className="fixed inset-0 bg-slate-900/40"
            onClick={() => setMobileOpen(false)}
          />
          <div className="relative z-10 flex w-60 flex-col">
            <button
              type="button"
              aria-label="Đóng menu"
              onClick={() => setMobileOpen(false)}
              className="absolute top-3 right-2.5 rounded-md p-1.5 text-slate-500 hover:bg-slate-200/70 hover:text-slate-900"
            >
              <X className="h-4 w-4" />
            </button>
            {renderSidebarContent()}
          </div>
        </div>
      )}

      {/* Main Content Area */}
      <div className="flex min-w-0 flex-1 flex-col lg:pl-60">
        {/* Compact 52px Topbar */}
        <header className="sticky top-0 z-20 flex h-[52px] items-center justify-between gap-3 border-b border-[#E2E8F0] bg-white px-4 sm:px-6">
          <div className="flex min-w-0 items-center gap-2.5">
            <button
              type="button"
              aria-label="Mở menu điều hướng"
              onClick={() => setMobileOpen(true)}
              className="rounded-md border border-[#E2E8F0] p-1.5 text-slate-600 hover:bg-slate-50 lg:hidden"
            >
              <Menu className="h-4 w-4" />
            </button>

            <nav aria-label="Breadcrumb" className="flex min-w-0 items-center gap-1.5 text-[13px]">
              {breadcrumbs.map((crumb, idx) => {
                const isLast = idx === breadcrumbs.length - 1
                return (
                  <Fragment key={`${crumb.label}-${idx}`}>
                    {idx > 0 && (
                      <ChevronRight
                        aria-hidden="true"
                        className="h-3.5 w-3.5 shrink-0 text-slate-400"
                      />
                    )}
                    {crumb.to && !isLast ? (
                      <Link
                        to={crumb.to}
                        className="truncate text-slate-500 transition-colors hover:text-slate-900"
                      >
                        {crumb.label}
                      </Link>
                    ) : (
                      <span
                        className={cn(
                          'truncate',
                          isLast
                            ? 'font-semibold text-slate-900'
                            : 'text-slate-500',
                          crumb.mono && 'font-mono text-[12.5px]',
                        )}
                      >
                        {crumb.label}
                      </span>
                    )}
                  </Fragment>
                )
              })}
            </nav>
          </div>

          <div className="flex shrink-0 items-center gap-2.5">
            {practitioner && !practitioner.isLicenseValid && (
              <Badge variant="danger" withDot className="hidden sm:inline-flex">
                GPHN hết hạn ({practitioner.licenseNumber})
              </Badge>
            )}
            {practitioner && practitioner.isLicenseValid && (
              <span className="hidden font-mono text-xs text-slate-500 md:inline">
                GPHN: {practitioner.licenseNumber}
              </span>
            )}
            <span
              title={primaryRoleLabel}
              className="inline-flex items-center gap-1.5 rounded-md border border-[#E2E8F0] bg-[#FAFBFC] px-2.5 py-1 font-mono text-[11.5px] font-medium text-slate-700 uppercase"
            >
              <span aria-hidden="true" className="h-1.5 w-1.5 rounded-full bg-[#0F766E]" />
              {primaryRoleCode}
            </span>
          </div>
        </header>

        <main className="mx-auto w-full max-w-[1400px] flex-1 px-4 py-5 sm:px-6">
          <Outlet />
        </main>
      </div>
    </div>
  )
}

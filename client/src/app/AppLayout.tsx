import {
  FileSpreadsheet,
  FlaskConical,
  GitBranch,
  Home,
  LogOut,
  Menu,
  Package,
  Shield,
  Stethoscope,
  UserCheck,
  Users,
  X,
} from 'lucide-react'
import { useState, type ReactNode } from 'react'
import { NavLink, Outlet } from 'react-router-dom'
import { Badge, Button } from '../shared/components/ui'
import { getRoleLabel } from '../shared/constants/domain'
import { cn } from '../shared/utils/cn'
import { useAuth } from './useAuth'

interface NavItem {
  to: string
  label: string
  icon: ReactNode
  end?: boolean
}

interface NavGroup {
  title: string
  adminOnly?: boolean
  items: NavItem[]
}

const NAV_GROUPS: NavGroup[] = [
  {
    title: 'Tổng quan',
    items: [
      {
        to: '/',
        label: 'Trang chủ & Hồ sơ',
        icon: <Home className="h-4 w-4" />,
        end: true,
      },
    ],
  },
  {
    title: 'Tài khoản & Nhân sự',
    adminOnly: true,
    items: [
      {
        to: '/admin/users',
        label: 'Quản lý Tài khoản',
        icon: <Users className="h-4 w-4" />,
      },
      {
        to: '/admin/practitioners',
        label: 'Nhân sự & Phân công',
        icon: <UserCheck className="h-4 w-4" />,
      },
    ],
  },
  {
    title: 'Danh mục & Định giá KSK',
    items: [
      {
        to: '/catalog/specialties',
        label: 'Chuyên khoa & Giá lẻ',
        icon: <GitBranch className="h-4 w-4" />,
      },
      {
        to: '/catalog/diagnostic-services',
        label: 'Danh mục CLS',
        icon: <FlaskConical className="h-4 w-4" />,
      },
      {
        to: '/catalog/templates',
        label: 'Biểu mẫu & Tham số',
        icon: <FileSpreadsheet className="h-4 w-4" />,
      },
      {
        to: '/catalog/service-packages',
        label: 'Gói khám dịch vụ',
        icon: <Package className="h-4 w-4" />,
      },
    ],
  },
]

export function AppLayout() {
  const { user, roles, practitioner, isAdmin, logout } = useAuth()
  const [mobileOpen, setMobileOpen] = useState(false)

  const visibleGroups = NAV_GROUPS.filter((group) => !group.adminOnly || isAdmin)
  const primaryRoleLabel = roles.length > 0 ? getRoleLabel(roles[0]) : 'Người dùng'

  const renderSidebarContent = () => (
    <div className="flex h-full flex-col bg-slate-900 text-slate-200">
      {/* Brand header */}
      <div className="flex h-15 items-center gap-3 border-b border-slate-800 px-4">
        <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-xl bg-teal-600 text-white shadow-xs">
          <Stethoscope className="h-5 w-5" />
        </div>
        <div className="min-w-0 flex-1">
          <p className="truncate text-sm font-bold tracking-tight text-white">HealthCheck KSK</p>
          <p className="truncate text-[11px] font-medium text-teal-300">Chuẩn TT 25/2026/TT-BYT</p>
        </div>
      </div>

      {/* Navigation groups */}
      <nav className="flex-1 space-y-5 overflow-y-auto px-3 py-4">
        {visibleGroups.map((group) => (
          <div key={group.title}>
            <div className="mb-1.5 flex items-center justify-between px-2.5">
              <p className="text-[11px] font-semibold tracking-wider text-slate-400 uppercase">
                {group.title}
              </p>
              {!isAdmin && group.title === 'Danh mục & Định giá KSK' && (
                <span className="rounded bg-slate-800 px-1.5 py-0.5 text-[10px] font-medium text-slate-400">
                  Tra cứu
                </span>
              )}
            </div>
            <ul className="space-y-1">
              {group.items.map((item) => (
                <li key={item.to}>
                  <NavLink
                    to={item.to}
                    end={item.end}
                    onClick={() => setMobileOpen(false)}
                    className={({ isActive }) =>
                      cn(
                        'flex items-center gap-2.5 rounded-lg px-3 py-2 text-xs font-medium transition-colors',
                        isActive
                          ? 'bg-teal-700 text-white shadow-2xs'
                          : 'text-slate-300 hover:bg-slate-800 hover:text-white',
                      )
                    }
                  >
                    {item.icon}
                    <span className="truncate">{item.label}</span>
                  </NavLink>
                </li>
              ))}
            </ul>
          </div>
        ))}
      </nav>

      {/* Current user summary in sidebar footer */}
      <div className="border-t border-slate-800 bg-slate-950/50 p-3.5">
        <div className="flex items-center gap-2.5">
          <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-full bg-teal-800 text-xs font-bold text-teal-100">
            {user?.fullName?.charAt(0).toUpperCase() ?? 'U'}
          </div>
          <div className="min-w-0 flex-1">
            <p className="truncate text-xs font-semibold text-white">{user?.fullName}</p>
            <p className="truncate text-[11px] text-slate-400">
              {primaryRoleLabel}
              {roles.length > 1 ? ` (+${roles.length - 1})` : ''}
            </p>
          </div>
        </div>
      </div>
    </div>
  )

  return (
    <div className="flex min-h-screen bg-slate-50">
      {/* Desktop Sidebar */}
      <aside className="hidden w-60 shrink-0 lg:fixed lg:inset-y-0 lg:z-30 lg:flex lg:flex-col">
        {renderSidebarContent()}
      </aside>

      {/* Mobile Sidebar Overlay */}
      {mobileOpen && (
        <div className="fixed inset-0 z-50 flex lg:hidden">
          <div
            aria-hidden="true"
            className="fixed inset-0 bg-slate-900/50"
            onClick={() => setMobileOpen(false)}
          />
          <div className="relative z-10 flex w-64 flex-col">
            <button
              type="button"
              aria-label="Đóng menu"
              onClick={() => setMobileOpen(false)}
              className="absolute top-3.5 right-3 rounded-lg p-1.5 text-slate-400 hover:bg-slate-800 hover:text-white"
            >
              <X className="h-4 w-4" />
            </button>
            {renderSidebarContent()}
          </div>
        </div>
      )}

      {/* Main Content Area */}
      <div className="flex min-w-0 flex-1 flex-col lg:pl-60">
        {/* Sticky Topbar */}
        <header className="sticky top-0 z-20 flex h-15 items-center justify-between gap-3 border-b border-slate-200 bg-white/95 px-4 backdrop-blur-xs sm:px-6">
          <div className="flex items-center gap-3">
            <button
              type="button"
              aria-label="Mở menu điều hướng"
              onClick={() => setMobileOpen(true)}
              className="rounded-lg border border-slate-200 p-2 text-slate-600 hover:bg-slate-100 lg:hidden"
            >
              <Menu className="h-4 w-4" />
            </button>
            <div className="hidden sm:block">
              <p className="text-xs font-semibold text-slate-800">
                Quản lý Quy trình Khám Sức Khỏe
              </p>
              <p className="text-[11px] text-slate-500">
                Phân hệ IAM, Danh mục Chuyên môn, Định giá &amp; Gói khám
              </p>
            </div>
          </div>

          <div className="flex items-center gap-2.5">
            {practitioner && (
              <Badge
                variant={practitioner.isLicenseValid ? 'teal' : 'danger'}
                className="hidden md:inline-flex"
              >
                GPHN: {practitioner.licenseNumber}
              </Badge>
            )}
            <Badge variant={isAdmin ? 'purple' : 'info'} className="hidden sm:inline-flex">
              <Shield className="h-3 w-3" />
              {primaryRoleLabel}
            </Badge>
            <Button
              variant="outline"
              size="sm"
              leftIcon={<LogOut className="h-3.5 w-3.5" />}
              onClick={logout}
            >
              Đăng xuất
            </Button>
          </div>
        </header>

        <main className="mx-auto w-full max-w-7xl flex-1 px-4 py-5 sm:px-6">
          <Outlet />
        </main>
      </div>
    </div>
  )
}

import {
  Award,
  CheckCircle2,
  ClipboardCheck,
  FileSpreadsheet,
  FlaskConical,
  GitBranch,
  Package,
  ShieldCheck,
  UserCheck,
  Users,
} from 'lucide-react'
import { Link } from 'react-router-dom'
import {
  Alert,
  Badge,
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '../shared/components/ui'
import { getRoleLabel } from '../shared/constants/domain'
import { formatDate, getLicenseExpiryStatus } from '../shared/utils/format'
import { useAuth } from './useAuth'

export function HomePage() {
  const { user, roles, practitioner, authorizedLeafSpecialties, isAdmin } = useAuth()

  if (!user) {
    return null
  }

  const expiryInfo = practitioner ? getLicenseExpiryStatus(practitioner.licenseExpiryDate) : null

  return (
    <div className="space-y-5">
      {/* Welcome Banner */}
      <div className="rounded-xl border border-teal-800/15 bg-gradient-to-r from-teal-900 to-teal-700 px-6 py-5 text-white shadow-xs">
        <div className="flex flex-wrap items-center justify-between gap-4">
          <div className="space-y-1">
            <p className="text-xs font-medium text-teal-100">
              Hệ thống Quản lý Quy trình Khám Sức Khỏe (Mẫu 03 — TT 25/2026/TT-BYT)
            </p>
            <h1 className="text-xl font-bold tracking-tight">
              Xin chào, {user.fullName}
            </h1>
            <p className="text-xs text-teal-100/90">
              Tài khoản: <span className="font-semibold text-white">{user.username}</span>
              {user.email ? ` • ${user.email}` : ''}
            </p>
          </div>
          <div className="flex flex-wrap items-center gap-1.5">
            {roles.map((role) => (
              <span
                key={role}
                className="inline-flex items-center gap-1 rounded-md border border-white/25 bg-white/15 px-2.5 py-1 text-xs font-semibold text-white backdrop-blur-xs"
              >
                <ShieldCheck className="h-3.5 w-3.5 text-teal-200" />
                {getRoleLabel(role)}
              </span>
            ))}
          </div>
        </div>
      </div>

      {/* Practitioner Profile Section (For Doctors, Nurses, Lab Techs) */}
      {practitioner ? (
        <div className="grid grid-cols-1 gap-5 lg:grid-cols-12">
          <Card className="lg:col-span-5">
            <CardHeader>
              <div>
                <CardTitle>Hồ sơ Chứng chỉ / Giấy phép Hành nghề</CardTitle>
                <CardDescription>
                  Thông tin pháp lý gắn với tài khoản chuyên môn hiện tại
                </CardDescription>
              </div>
              <Badge variant={practitioner.isLicenseValid ? 'active' : 'danger'}>
                {practitioner.isLicenseValid ? 'GPHN Hợp lệ' : 'GPHN Hết hiệu lực'}
              </Badge>
            </CardHeader>
            <CardContent className="space-y-3 text-sm">
              <div className="grid grid-cols-2 gap-3 rounded-lg bg-slate-50 p-3.5">
                <div>
                  <p className="text-xs text-slate-500">Mã nhân sự</p>
                  <p className="font-semibold text-slate-900">{practitioner.practitionerCode}</p>
                </div>
                <div>
                  <p className="text-xs text-slate-500">Chức danh chuyên môn</p>
                  <p className="font-semibold text-slate-900">{practitioner.professionalTitle}</p>
                </div>
                <div>
                  <p className="text-xs text-slate-500">Số GPHN / CCHN</p>
                  <p className="font-mono text-xs font-semibold text-teal-800">
                    {practitioner.licenseNumber}
                  </p>
                </div>
                <div>
                  <p className="text-xs text-slate-500">Thẩm quyền Kết luận KSK</p>
                  {practitioner.canConcludeKsk ? (
                    <Badge variant="teal" className="mt-0.5">
                      Được ký Kết luận KSK
                    </Badge>
                  ) : (
                    <Badge variant="retired" className="mt-0.5">
                      Không ký tổng kết
                    </Badge>
                  )}
                </div>
                <div>
                  <p className="text-xs text-slate-500">Ngày cấp GPHN</p>
                  <p className="font-medium text-slate-800">
                    {formatDate(practitioner.licenseIssuedDate)}
                  </p>
                </div>
                <div>
                  <p className="text-xs text-slate-500">Ngày hết hạn</p>
                  <div className="flex flex-wrap items-center gap-1.5">
                    <span className="font-medium text-slate-800">
                      {practitioner.licenseExpiryDate
                        ? formatDate(practitioner.licenseExpiryDate)
                        : 'Không thời hạn'}
                    </span>
                    {expiryInfo?.status === 'expiring_soon' && (
                      <Badge variant="draft">Sắp hết hạn</Badge>
                    )}
                    {expiryInfo?.status === 'expired' && (
                      <Badge variant="danger">Đã hết hạn</Badge>
                    )}
                  </div>
                </div>
              </div>
            </CardContent>
          </Card>

          <Card className="lg:col-span-7">
            <CardHeader>
              <div>
                <CardTitle>Phân công Chuyên khoa Được phép Khám &amp; Ký</CardTitle>
                <CardDescription>
                  Kiểm soát phân quyền Lớp 2 theo văn bản phân công còn hiệu lực
                </CardDescription>
              </div>
              <Badge variant="teal">{authorizedLeafSpecialties.length} bàn khám lá</Badge>
            </CardHeader>
            <CardContent className="space-y-4">
              {practitioner.assignedSpecialties.length > 0 ? (
                <div className="rounded-lg border border-slate-200">
                  <Table>
                    <TableHeader>
                      <TableRow>
                        <TableHead>Chuyên khoa phân công</TableHead>
                        <TableHead>Số QĐ phân công</TableHead>
                        <TableHead>Hiệu lực</TableHead>
                      </TableRow>
                    </TableHeader>
                    <TableBody>
                      {practitioner.assignedSpecialties.map((item) => (
                        <TableRow key={`${item.specialtyId}-${item.assignmentDecisionNo}`}>
                          <TableCell>
                            <div className="font-medium text-slate-900">{item.name}</div>
                            <div className="text-xs text-slate-500">
                              Mã: <span className="font-mono">{item.code}</span>
                              {!item.isLeaf && (
                                <span className="ml-1.5 font-medium text-teal-700">
                                  (Nhóm khoa cha — ký toàn bộ mục con)
                                </span>
                              )}
                            </div>
                          </TableCell>
                          <TableCell className="font-mono text-xs text-slate-700">
                            {item.assignmentDecisionNo}
                          </TableCell>
                          <TableCell className="text-xs text-slate-600">
                            {formatDate(item.effectiveFrom)} →{' '}
                            {item.effectiveTo ? formatDate(item.effectiveTo) : 'Không thời hạn'}
                          </TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </div>
              ) : (
                <Alert variant="info" title="Chưa có văn bản phân công chuyên khoa lâm sàng">
                  Nhân sự hiện chưa gắn phân công bàn khám chuyên khoa lâm sàng (áp dụng với Điều
                  dưỡng đo sinh hiệu hoặc Nhân sự Cận lâm sàng).
                </Alert>
              )}

              {authorizedLeafSpecialties.length > 0 && (
                <div>
                  <p className="mb-2 text-xs font-semibold text-slate-600">
                    Danh sách chuyên khoa lá mở khóa trên hồ sơ KSK:
                  </p>
                  <div className="flex flex-wrap gap-1.5">
                    {authorizedLeafSpecialties.map((leaf) => (
                      <Badge key={leaf.specialtyId} variant="active">
                        <CheckCircle2 className="h-3 w-3" />
                        {leaf.name} ({leaf.code})
                      </Badge>
                    ))}
                  </div>
                </div>
              )}
            </CardContent>
          </Card>
        </div>
      ) : (
        !isAdmin && (
          <Card>
            <CardContent className="flex items-start gap-3.5 py-5">
              <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-teal-50 text-teal-700">
                <Award className="h-5 w-5" />
              </div>
              <div className="space-y-1">
                <h2 className="text-sm font-semibold text-slate-900">
                  Thông tin vai trò nghiệp vụ của bạn
                </h2>
                <p className="text-xs leading-relaxed text-slate-600">
                  Tài khoản đang hoạt động với vai trò{' '}
                  <span className="font-semibold text-slate-800">
                    {roles.map((r) => getRoleLabel(r)).join(', ')}
                  </span>
                  . Vai trò này không yêu cầu gắn hồ sơ Giấy phép hành nghề lâm sàng (GPHN) và có
                  quyền tra cứu danh mục chuyên khoa, dịch vụ cận lâm sàng, biểu mẫu và bảng giá gói
                  khám hiện hành ở thanh điều hướng bên trái.
                </p>
              </div>
            </CardContent>
          </Card>
        )
      )}

      {/* Quick Navigation Modules */}
      <div>
        <h2 className="mb-3 text-sm font-semibold text-slate-800">
          {isAdmin
            ? 'Phân hệ Quản trị IAM, Danh mục, Định giá & Gói khám'
            : 'Tra cứu Danh mục Chuyên môn & Gói khám'}
        </h2>
        <div className="grid grid-cols-1 gap-3.5 sm:grid-cols-2 xl:grid-cols-3">
          {isAdmin && (
            <>
              <QuickNavCard
                to="/admin/users"
                icon={<Users className="h-5 w-5" />}
                title="Quản lý Tài khoản"
                description="Tạo tài khoản nội bộ, phân quyền 9 vai trò RBAC và kiểm soát trạng thái hoạt động."
                badge="Chỉ ADMIN"
              />
              <QuickNavCard
                to="/admin/practitioners"
                icon={<UserCheck className="h-5 w-5" />}
                title="Nhân sự & Văn bản phân công"
                description="Quản lý GPHN/CCHN, cờ ký kết luận KSK và gán chuyên khoa cha NOI hoặc khoa lá."
                badge="Chỉ ADMIN"
              />
            </>
          )}
          <QuickNavCard
            to="/catalog/specialties"
            icon={<GitBranch className="h-5 w-5" />}
            title="Chuyên khoa 2 tầng & Giá lẻ"
            description="Cấu trúc Nội khoa (8 mục con a–h), 6 chuyên khoa độc lập và đơn giá khám lẻ."
            badge={isAdmin ? 'Cấu hình' : 'Tra cứu'}
          />
          <QuickNavCard
            to="/catalog/diagnostic-services"
            icon={<FlaskConical className="h-5 w-5" />}
            title="Danh mục Cận lâm sàng"
            description="Huyết học, Hóa sinh, Nước tiểu, CĐHA-TDCN kèm ngưỡng tham chiếu Nam/Nữ."
            badge={isAdmin ? 'Cấu hình' : 'Tra cứu'}
          />
          <QuickNavCard
            to="/catalog/templates"
            icon={<FileSpreadsheet className="h-5 w-5" />}
            title="Biểu mẫu & Tham số lâm sàng"
            description="Quản lý vòng đời DRAFT / ACTIVE / RETIRED của Mẫu 03 và bộ tham số khám."
            badge={isAdmin ? 'Cấu hình' : 'Tra cứu'}
          />
          <QuickNavCard
            to="/catalog/service-packages"
            icon={<Package className="h-5 w-5" />}
            title="Gói khám dịch vụ"
            description="Thiết lập gói KSK đi học/đi làm, định kỳ và đối chiếu giá gói so với tổng giá lẻ."
            badge={isAdmin ? 'Cấu hình' : 'Tra cứu'}
          />
        </div>
      </div>
    </div>
  )
}

function QuickNavCard({
  to,
  icon,
  title,
  description,
  badge,
}: {
  to: string
  icon: React.ReactNode
  title: string
  description: string
  badge: string
}) {
  return (
    <Link
      to={to}
      className="group flex flex-col justify-between rounded-xl border border-slate-200 bg-white p-4 shadow-2xs transition-all hover:border-teal-600/50 hover:shadow-sm"
    >
      <div>
        <div className="flex items-center justify-between gap-2">
          <div className="flex h-9 w-9 items-center justify-center rounded-lg bg-teal-50 text-teal-700 transition-colors group-hover:bg-teal-700 group-hover:text-white">
            {icon}
          </div>
          <Badge variant={badge === 'Chỉ ADMIN' ? 'purple' : badge === 'Cấu hình' ? 'teal' : 'retired'}>
            <ClipboardCheck className="h-3 w-3" />
            {badge}
          </Badge>
        </div>
        <h3 className="mt-3 text-sm font-semibold text-slate-900 group-hover:text-teal-800">
          {title}
        </h3>
        <p className="mt-1 text-xs leading-relaxed text-slate-500">{description}</p>
      </div>
    </Link>
  )
}

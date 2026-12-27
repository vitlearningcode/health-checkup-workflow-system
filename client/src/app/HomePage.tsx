import { ArrowRight } from 'lucide-react'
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
import {
  CLINICAL_STATION_ALLOWED_ROLES,
  CONCLUSIONS_ALLOWED_ROLES,
  DASHBOARD_ALLOWED_ROLES,
  DIAGNOSTIC_QUEUE_ALLOWED_ROLES,
  VITALS_ALLOWED_ROLES,
  getRoleLabel,
} from '../shared/constants/domain'
import { formatDate, getLicenseExpiryStatus } from '../shared/utils/format'
import { useAuth } from './useAuth'

export function HomePage() {
  const { user, roles, practitioner, authorizedLeafSpecialties, isAdmin, hasAnyRole } = useAuth()

  if (!user) {
    return null
  }

  const expiryInfo = practitioner ? getLicenseExpiryStatus(practitioner.licenseExpiryDate) : null
  const roleNames = roles.map((r) => getRoleLabel(r)).join(' · ')
  const canAccessReception = hasAnyRole(['RECEPTIONIST', 'ADMIN'])
  const canAccessBilling = hasAnyRole(['CASHIER', 'ADMIN'])
  const canAccessVitals = hasAnyRole(VITALS_ALLOWED_ROLES)
  const canAccessClinical = hasAnyRole(CLINICAL_STATION_ALLOWED_ROLES)
  const canAccessDiagnostics = hasAnyRole(DIAGNOSTIC_QUEUE_ALLOWED_ROLES)
  const canAccessConclusions = hasAnyRole(CONCLUSIONS_ALLOWED_ROLES)
  const canAccessDashboard = hasAnyRole(DASHBOARD_ALLOWED_ROLES)
  const canAccessAnyOperation =
    canAccessReception ||
    canAccessBilling ||
    canAccessVitals ||
    canAccessClinical ||
    canAccessDiagnostics ||
    canAccessConclusions ||
    canAccessDashboard

  return (
    <div className="space-y-4">
      {/* Page Header */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <div className="flex flex-wrap items-center gap-2">
            <span className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
              PHIÊN LÀM VIỆC HIỆN TẠI
            </span>
            <Badge variant="active" withDot>
              Đang trực tuyến
            </Badge>
          </div>
          <h1 className="mt-1 text-xl font-bold tracking-tight text-slate-900">
            {user.fullName}
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            Hệ thống Quản lý Quy trình Khám Sức Khỏe — Chuẩn Mẫu số 03 (TT 25/2026/TT-BYT)
          </p>
        </div>
      </div>

      {/* 4-Column Flat Summary Strip */}
      <div className="grid grid-cols-1 divide-y divide-[#E2E8F0] rounded-md border border-[#E2E8F0] bg-white sm:grid-cols-2 sm:divide-y-0 lg:grid-cols-4 lg:divide-x">
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Tài khoản đăng nhập</p>
          <p className="mt-1 truncate font-mono text-[14px] font-semibold text-slate-900">
            {user.username}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Vai trò RBAC (Lớp 1)</p>
          <p className="mt-1 truncate text-[13.5px] font-semibold text-slate-900" title={roleNames}>
            {roleNames || 'Người dùng'}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Hồ sơ hành nghề (Lớp 2)</p>
          <p className="mt-1 truncate font-mono text-[13.5px] font-semibold text-slate-900">
            {practitioner
              ? `${practitioner.practitionerCode} · ${practitioner.licenseNumber}`
              : 'Không gắn GPHN'}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Phạm vi bàn khám lá</p>
          <p className="mt-1 text-[14px] font-semibold text-slate-900 tabular-nums">
            {practitioner
              ? `${authorizedLeafSpecialties.length} khoa lá${practitioner.canConcludeKsk ? ' · Ký KL' : ''}`
              : isAdmin
                ? 'Toàn quyền quản trị'
                : 'Tra cứu danh mục'}
          </p>
        </div>
      </div>

      {/* Practitioner Legal Profile & Assigned Specialties */}
      {practitioner ? (
        <div className="grid grid-cols-1 gap-4 lg:grid-cols-12">
          <Card className="lg:col-span-5">
            <CardHeader>
              <div>
                <CardTitle>Hồ sơ Giấy phép Hành nghề (GPHN)</CardTitle>
                <CardDescription>
                  Thông tin pháp lý gắn với tài khoản chuyên môn
                </CardDescription>
              </div>
              <Badge variant={practitioner.isLicenseValid ? 'active' : 'danger'} withDot>
                {practitioner.isLicenseValid ? 'Hợp lệ' : 'Hết hiệu lực'}
              </Badge>
            </CardHeader>
            <CardContent className="p-0">
              <dl className="divide-y divide-slate-100 text-[13px]">
                <div className="flex items-center justify-between px-4 py-2.5">
                  <dt className="text-slate-500">Mã nhân sự</dt>
                  <dd className="font-mono font-semibold text-slate-900">
                    {practitioner.practitionerCode}
                  </dd>
                </div>
                <div className="flex items-center justify-between px-4 py-2.5">
                  <dt className="text-slate-500">Chức danh chuyên môn</dt>
                  <dd className="font-medium text-slate-900">{practitioner.professionalTitle}</dd>
                </div>
                <div className="flex items-center justify-between px-4 py-2.5">
                  <dt className="text-slate-500">Số GPHN / CCHN</dt>
                  <dd className="font-mono font-medium text-slate-900">
                    {practitioner.licenseNumber}
                  </dd>
                </div>
                <div className="flex items-center justify-between px-4 py-2.5">
                  <dt className="text-slate-500">Ngày cấp · Hết hạn</dt>
                  <dd className="flex items-center gap-2 font-mono text-xs text-slate-700 tabular-nums">
                    <span>
                      {formatDate(practitioner.licenseIssuedDate)} →{' '}
                      {practitioner.licenseExpiryDate
                        ? formatDate(practitioner.licenseExpiryDate)
                        : 'Vô thời hạn'}
                    </span>
                    {expiryInfo?.status === 'expiring_soon' && (
                      <Badge variant="draft" withDot>
                        Sắp hết hạn
                      </Badge>
                    )}
                    {expiryInfo?.status === 'expired' && (
                      <Badge variant="danger" withDot>
                        Đã hết hạn
                      </Badge>
                    )}
                  </dd>
                </div>
                <div className="flex items-center justify-between px-4 py-2.5">
                  <dt className="text-slate-500">Thẩm quyền Kết luận KSK</dt>
                  <dd className="font-medium text-slate-800">
                    {practitioner.canConcludeKsk
                      ? 'Được phép ký Kết luận KSK'
                      : 'Không ký tổng kết'}
                  </dd>
                </div>
              </dl>
            </CardContent>
          </Card>

          <Card className="lg:col-span-7">
            <CardHeader>
              <div>
                <CardTitle>Phân công Chuyên khoa Được phép Khám &amp; Ký</CardTitle>
                <CardDescription>
                  Kiểm soát phân quyền Lớp 2 theo quyết định phân công hiện hành
                </CardDescription>
              </div>
              <span className="font-mono text-xs text-slate-500 tabular-nums">
                {authorizedLeafSpecialties.length} khoa lá mở khóa
              </span>
            </CardHeader>
            <CardContent className="p-0">
              {practitioner.assignedSpecialties.length > 0 ? (
                <>
                  <Table>
                    <TableHeader>
                      <TableRow>
                        <TableHead>Chuyên khoa phân công</TableHead>
                        <TableHead>Số QĐ phân công</TableHead>
                        <TableHead>Thời hạn hiệu lực</TableHead>
                      </TableRow>
                    </TableHeader>
                    <TableBody>
                      {practitioner.assignedSpecialties.map((item) => (
                        <TableRow key={`${item.specialtyId}-${item.assignmentDecisionNo}`}>
                          <TableCell>
                            <p className="font-mono text-xs font-medium text-slate-900">
                              {item.code}
                            </p>
                            <p className="text-[13px] text-slate-600">
                              {item.name}
                              {!item.isLeaf ? ' · Nhóm cha (8 khoa lá a–h)' : ''}
                            </p>
                          </TableCell>
                          <TableCell className="font-mono text-xs text-slate-700">
                            {item.assignmentDecisionNo}
                          </TableCell>
                          <TableCell className="font-mono text-xs text-slate-600 tabular-nums">
                            {formatDate(item.effectiveFrom)} →{' '}
                            {item.effectiveTo ? formatDate(item.effectiveTo) : 'Hiện hành'}
                          </TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>

                  {authorizedLeafSpecialties.length > 0 && (
                    <div className="border-t border-[#E2E8F0] bg-[#FAFBFC] px-4 py-2.5 text-xs text-slate-600">
                      <span className="font-semibold text-slate-700">Bàn khám lá hiệu lực: </span>
                      <span>
                        {authorizedLeafSpecialties.map((leaf) => leaf.name).join(' · ')}
                      </span>
                    </div>
                  )}
                </>
              ) : (
                <div className="p-4">
                  <Alert variant="info" title="Chưa gắn quyết định phân công bàn khám chuyên khoa">
                    Nhân sự hiện không gắn bàn khám chuyên khoa lâm sàng (áp dụng đối với Điều dưỡng
                    sinh hiệu hoặc Nhân sự Cận lâm sàng).
                  </Alert>
                </div>
              )}
            </CardContent>
          </Card>
        </div>
      ) : (
        !isAdmin && (
          <Alert variant="info" title="Phạm vi quyền hạn tài khoản">
            Tài khoản đang đăng nhập với vai trò <strong>{roleNames}</strong> (không yêu cầu gắn
            GPHN lâm sàng).{' '}
            {canAccessReception && canAccessBilling
              ? 'Được phép truy cập đầy đủ quầy Tiếp nhận, Khám đoàn & Check-in, Xác nhận thanh toán đầu vào và tra cứu danh mục.'
              : canAccessReception
                ? 'Được phép thao tác tại quầy Tiếp nhận & Hồ sơ KSK, Tiếp nhận cá nhân (22 câu tiền sử), Hợp đồng đoàn, Import Excel & Check-in.'
                : canAccessBilling
                  ? 'Được phép thao tác tại quầy Xác nhận thanh toán đầu vào, đối chiếu bảng kê, in phiếu thu và tra cứu danh mục.'
                  : 'Được phép tra cứu danh mục chuyên khoa, dịch vụ CLS, biểu mẫu và bảng giá gói khám hiện hành.'}
          </Alert>
        )
      )}

      {/* Phase 3A & 3B Operational Workstations */}
      {canAccessAnyOperation && (
        <div className="space-y-2.5">
          <div className="flex items-center justify-between">
            <h2 className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
              QUẦY VẬN HÀNH KHÁM SỨC KHỎE
            </h2>
          </div>

          <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 xl:grid-cols-4">
            {canAccessReception && (
              <>
                <QuickNavTile
                  to="/reception"
                  code="KSK · RECEPTION"
                  title="Tiếp nhận & Hồ sơ KSK"
                  description="Tra cứu hồ sơ cá nhân/khám đoàn, quản lý danh bạ bệnh nhân và theo dõi trạng thái."
                  mode="Lễ tân"
                />
                <QuickNavTile
                  to="/reception/new"
                  code="KSK · INTAKE"
                  title="Tiếp nhận cá nhân mới"
                  description="Tra cứu CCCD 12 số, chọn gói hoặc khám theo yêu cầu, khai 22 câu tiền sử Mẫu số 03 và tạo hồ sơ."
                  mode="Lễ tân"
                />
              </>
            )}
            {canAccessBilling && (
              <QuickNavTile
                to="/billing"
                code="BILLING · INTAKE"
                title="Xác nhận thanh toán đầu vào"
                description="Hàng đợi chờ thu, xác nhận Tiền mặt / Chuyển khoản mở khóa khám và in phiếu thu."
                mode="Thu ngân"
              />
            )}
            {canAccessReception && (
              <QuickNavTile
                to="/corporate-contracts"
                code="KSK · CORPORATE"
                title="Khám đoàn & Quầy Check-in"
                description="Hợp đồng doanh nghiệp, nhập danh sách Excel kiểm tra trùng lặp và tiếp đón ngày khám."
                mode="Lễ tân"
              />
            )}
            {canAccessVitals && (
              <QuickNavTile
                to="/vitals"
                code="KSK · VITALS"
                title="Đo thể lực & Sinh hiệu"
                description="Trạm điều dưỡng ghi nhận chiều cao, cân nặng, xem trước BMI, huyết áp, mạch và phân loại thể lực."
                mode="Điều dưỡng"
              />
            )}
            {canAccessClinical && (
              <QuickNavTile
                to="/clinical-stations"
                code="KSK · CLINICAL"
                title="Khám chuyên khoa song song"
                description="Biểu mẫu động theo chuyên khoa lá, khám gom 8 mục Nội khoa (a–h), miễn khám và chỉ định bổ sung."
                mode="Bác sĩ CK"
              />
            )}
            {canAccessDiagnostics && (
              <QuickNavTile
                to="/diagnostics"
                code="DIAGNOSTICS · WORKLIST"
                title="Thực hiện & Trả kết quả CLS"
                description="Hàng đợi phiếu CLS theo 4 nhóm, nhập kết quả định lượng, mô tả, bảng đa chỉ số và cảnh báo bất thường."
                mode="KTV / BS CLS"
              />
            )}
            {canAccessConclusions && (
              <QuickNavTile
                to="/conclusions"
                code="KSK · CONCLUSION"
                title="Bác sĩ Kết luận"
                description="Rà soát tổng hợp sinh hiệu, chuyên khoa, CLS; chốt kết luận, mở đính chính và xuất Giấy KSK PDF Mẫu 03."
                mode="BS Kết luận"
              />
            )}
            {canAccessDashboard && (
              <QuickNavTile
                to="/dashboard"
                code="REPORTING · OVERVIEW"
                title="Tổng quan vận hành"
                description="Theo dõi chỉ số tiếp nhận, tỷ lệ hoàn tất kết luận, cơ cấu phân loại sức khỏe, điểm nghẽn và tiến độ đoàn."
                mode="Quản trị"
              />
            )}
          </div>
        </div>
      )}

      {/* Phase 2 Functional Directory */}
      <div className="space-y-2.5">
        <div className="flex items-center justify-between">
          <h2 className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            {isAdmin
              ? 'PHÂN HỆ QUẢN TRỊ IAM, DANH MỤC & ĐỊNH GIÁ'
              : 'DANH MỤC CHUYÊN MÔN & ĐỊNH GIÁ HIỆN HÀNH'}
          </h2>
        </div>

        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 xl:grid-cols-3">
          <QuickNavTile
            to="/catalog/specialties"
            code="CATALOG · SPECIALTIES"
            title="Chuyên khoa 2 tầng & Giá lẻ"
            description="Cấu trúc Nội khoa (8 mục con a–h), 6 chuyên khoa độc lập và đơn giá khám lẻ."
            mode={isAdmin ? 'Cấu hình' : 'Chỉ đọc'}
          />
          <QuickNavTile
            to="/catalog/diagnostic-services"
            code="CATALOG · DIAGNOSTICS"
            title="Danh mục Cận lâm sàng"
            description="Huyết học, Hóa sinh, Nước tiểu, CĐHA-TDCN kèm ngưỡng tham chiếu Nam/Nữ."
            mode={isAdmin ? 'Cấu hình' : 'Chỉ đọc'}
          />
          <QuickNavTile
            to="/catalog/templates"
            code="CATALOG · TEMPLATES"
            title="Biểu mẫu & Tham số lâm sàng"
            description="Quản lý vòng đời pháp lý bản nháp, đang áp dụng, ngừng áp dụng của Mẫu số 03 và bộ chỉ tiêu."
            mode={isAdmin ? 'Cấu hình' : 'Chỉ đọc'}
          />
          <QuickNavTile
            to="/catalog/service-packages"
            code="CATALOG · PACKAGES"
            title="Gói khám dịch vụ"
            description="Thiết lập gói KSK đi học/đi làm, định kỳ và đối chiếu giá trọn gói với tổng giá lẻ."
            mode={isAdmin ? 'Cấu hình' : 'Chỉ đọc'}
          />
          {isAdmin && (
            <>
              <QuickNavTile
                to="/admin/users"
                code="IAM · ACCOUNTS"
                title="Tài khoản người dùng"
                description="Khởi tạo tài khoản Argon2id, phân quyền 9 vai trò RBAC và khóa/mở tài khoản."
                mode="ADMIN"
              />
              <QuickNavTile
                to="/admin/practitioners"
                code="IAM · PRACTITIONERS"
                title="Nhân sự hành nghề & Phân công"
                description="Quản lý GPHN/CCHN, thẩm quyền ký Kết luận KSK và gán quyết định chuyên khoa."
                mode="ADMIN"
              />
            </>
          )}
        </div>
      </div>
    </div>
  )
}

function QuickNavTile({
  to,
  code,
  title,
  description,
  mode,
}: {
  to: string
  code: string
  title: string
  description: string
  mode: string
}) {
  return (
    <Link
      to={to}
      className="group flex flex-col justify-between rounded-md border border-[#E2E8F0] bg-white p-4 transition-colors hover:border-[#0F766E]"
    >
      <div>
        <div className="flex items-center justify-between gap-2">
          <span className="font-mono text-[10.5px] font-medium tracking-wider text-slate-400 uppercase">
            {code}
          </span>
          <span className="font-mono text-[11px] text-slate-500">{mode}</span>
        </div>
        <h3 className="mt-1.5 text-[14px] font-semibold text-slate-900 group-hover:text-[#0F766E]">
          {title}
        </h3>
        <p className="mt-1 text-xs leading-relaxed text-slate-500">{description}</p>
      </div>
      <div className="mt-3 flex items-center gap-1 text-xs font-medium text-[#0F766E]">
        <span>Mở phân hệ</span>
        <ArrowRight className="h-3.5 w-3.5 transition-transform group-hover:translate-x-0.5" />
      </div>
    </Link>
  )
}

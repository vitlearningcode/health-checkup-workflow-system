import {
  Edit3,
  GitBranch,
  Plus,
  Search,
} from 'lucide-react'
import { useMemo, useState } from 'react'
import { extractApiErrorMessage } from '../../shared/api/problemDetails'
import {
  Alert,
  Badge,
  Button,
  Card,
  CardContent,
  EmptyTableState,
  Input,
  PageLoader,
  Select,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '../../shared/components/ui'
import { formatDate, getLicenseExpiryStatus } from '../../shared/utils/format'
import { PractitionerAssignmentsDrawer } from './components/PractitionerAssignmentsDrawer'
import { PractitionerFormModal } from './components/PractitionerFormModal'
import { usePractitionersQuery } from './hooks'
import type { PractitionerDto } from './types'

export function PractitionersPage() {
  const [search, setSearch] = useState('')
  const [concludeFilter, setConcludeFilter] = useState<'all' | 'yes' | 'no'>('all')
  const [statusFilter, setStatusFilter] = useState<'all' | 'active'>('all')

  const [isFormOpen, setIsFormOpen] = useState(false)
  const [editingPractitioner, setEditingPractitioner] = useState<PractitionerDto | null>(null)
  const [assigningPractitioner, setAssigningPractitioner] = useState<PractitionerDto | null>(
    null,
  )

  const practitionersQuery = usePractitionersQuery()
  const allPractitioners = useMemo(
    () => practitionersQuery.data ?? [],
    [practitionersQuery.data],
  )

  const stats = useMemo(() => {
    let active = 0
    let canConclude = 0
    let licenseAlerts = 0
    for (const p of allPractitioners) {
      if (p.isActive) active += 1
      if (p.canConcludeKsk) canConclude += 1
      const exp = getLicenseExpiryStatus(p.licenseExpiryDate)
      if (exp.status === 'expired' || exp.status === 'expiring_soon') {
        licenseAlerts += 1
      }
    }
    return { total: allPractitioners.length, active, canConclude, licenseAlerts }
  }, [allPractitioners])

  const practitioners = useMemo(() => {
    const kw = search.trim().toLowerCase()
    return allPractitioners.filter((p) => {
      if (statusFilter === 'active' && !p.isActive) {
        return false
      }
      if (concludeFilter === 'yes' && !p.canConcludeKsk) {
        return false
      }
      if (concludeFilter === 'no' && p.canConcludeKsk) {
        return false
      }
      if (!kw) {
        return true
      }
      return (
        p.practitionerCode.toLowerCase().includes(kw) ||
        p.fullName.toLowerCase().includes(kw) ||
        p.licenseNumber.toLowerCase().includes(kw) ||
        (p.username?.toLowerCase().includes(kw) ?? false)
      )
    })
  }, [allPractitioners, statusFilter, concludeFilter, search])

  const openCreateModal = () => {
    setEditingPractitioner(null)
    setIsFormOpen(true)
  }

  const openEditModal = (practitioner: PractitionerDto) => {
    setEditingPractitioner(practitioner)
    setIsFormOpen(true)
  }

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <span className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            QUẢN TRỊ HỆ THỐNG
          </span>
          <h1 className="mt-1 text-xl font-bold tracking-tight text-slate-900">
            Nhân sự Hành nghề &amp; Văn bản Phân công Chuyên khoa
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            Quản lý giấy phép hành nghề (GPHN/CCHN), cờ ký Kết luận KSK và phân quyền chuyên khoa
            Lớp 2.
          </p>
        </div>
        <Button
          variant="primary"
          size="sm"
          leftIcon={<Plus className="h-3.5 w-3.5" />}
          onClick={openCreateModal}
        >
          Thêm hồ sơ hành nghề
        </Button>
      </div>

      {/* Unified Summary Strip */}
      <div className="grid grid-cols-2 divide-x divide-y divide-slate-200 rounded-md border border-[#E2E8F0] bg-white sm:grid-cols-4 sm:divide-y-0">
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Tổng nhân sự y tế</p>
          <p className="mt-1 text-[15px] font-semibold text-slate-900 tabular-nums">
            {stats.total} hồ sơ
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Đang hoạt động</p>
          <p className="mt-1 text-[15px] font-semibold text-emerald-700 tabular-nums">
            {stats.active}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Thẩm quyền ký Kết luận KSK</p>
          <p className="mt-1 text-[15px] font-semibold text-[#0F766E] tabular-nums">
            {stats.canConclude} bác sĩ
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Cảnh báo hạn GPHN</p>
          <p
            className={`mt-1 text-[15px] font-semibold tabular-nums ${
              stats.licenseAlerts > 0 ? 'text-red-700' : 'text-slate-600'
            }`}
          >
            {stats.licenseAlerts} hồ sơ
          </p>
        </div>
      </div>

      <Card>
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-[#E2E8F0] px-4 py-3">
          <h2 className="text-[15px] font-bold tracking-tight text-slate-900">
            Danh sách nhân sự hành nghề
          </h2>
          <span className="font-mono text-[11.5px] text-slate-400">
            LỚP 2 · GPHN &amp; PHÂN CÔNG
          </span>
        </div>

        <div className="flex flex-wrap items-center justify-between gap-2.5 border-b border-[#E2E8F0] bg-white px-4 py-2.5">
          <div className="flex flex-1 flex-wrap items-center gap-2.5">
            <div className="w-full sm:w-68">
              <Input
                placeholder="Tìm mã NS, họ tên, số GPHN..."
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                leftElement={<Search className="h-3.5 w-3.5" />}
              />
            </div>
            <div className="w-full sm:w-52">
              <Select
                aria-label="Lọc quyền ký kết luận"
                value={concludeFilter}
                onChange={(e) => setConcludeFilter(e.target.value as 'all' | 'yes' | 'no')}
                options={[
                  { value: 'all', label: 'Tất cả thẩm quyền ký' },
                  { value: 'yes', label: 'Được ký Kết luận KSK' },
                  { value: 'no', label: 'Không ký tổng kết' },
                ]}
              />
            </div>
            <div className="w-full sm:w-44">
              <Select
                aria-label="Lọc trạng thái hoạt động"
                value={statusFilter}
                onChange={(e) => setStatusFilter(e.target.value as 'all' | 'active')}
                options={[
                  { value: 'all', label: 'Mọi trạng thái' },
                  { value: 'active', label: 'Đang hoạt động' },
                ]}
              />
            </div>
          </div>

          <span className="font-mono text-xs text-slate-500 tabular-nums">
            {practitioners.length} hồ sơ
          </span>
        </div>

        <CardContent className="p-0">
          {practitionersQuery.isLoading ? (
            <div className="p-6">
              <PageLoader message="Đang tải danh sách nhân sự hành nghề..." />
            </div>
          ) : practitionersQuery.isError ? (
            <div className="p-4">
              <Alert
                variant="error"
                title="Không tải được dữ liệu nhân sự"
                action={
                  <Button
                    variant="outline"
                    size="xs"
                    onClick={() => void practitionersQuery.refetch()}
                  >
                    Thử tải lại
                  </Button>
                }
              >
                {extractApiErrorMessage(practitionersQuery.error)}
              </Alert>
            </div>
          ) : (
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>MÃ &amp; HỌ TÊN</TableHead>
                  <TableHead>CHỨC DANH · SỐ GPHN</TableHead>
                  <TableHead>HIỆU LỰC GPHN</TableHead>
                  <TableHead>THẨM QUYỀN</TableHead>
                  <TableHead>CHUYÊN KHOA PHÂN CÔNG</TableHead>
                  <TableHead>TRẠNG THÁI</TableHead>
                  <TableHead className="text-right">THAO TÁC</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {practitioners.length === 0 ? (
                  <EmptyTableState
                    colSpan={7}
                    title="Chưa có hồ sơ nhân sự phù hợp"
                    description="Hãy thử thay đổi bộ lọc hoặc tạo mới hồ sơ hành nghề."
                  />
                ) : (
                  practitioners.map((p) => {
                    const expiry = getLicenseExpiryStatus(p.licenseExpiryDate)
                    const assignedSummary = p.specialties
                      .map((s) =>
                        !s.specialtyIsLeaf
                          ? `${s.specialtyName} (8 khoa lá)`
                          : s.specialtyName,
                      )
                      .join(' · ')

                    return (
                      <TableRow key={p.id}>
                        <TableCell>
                          <p className="font-mono text-xs font-medium text-slate-900">
                            {p.practitionerCode}
                            {p.username && (
                              <span className="text-slate-400"> · {p.username}</span>
                            )}
                          </p>
                          <p className="font-medium text-slate-800">{p.fullName}</p>
                        </TableCell>
                        <TableCell>
                          <p className="font-mono text-xs font-medium text-slate-900">
                            {p.licenseNumber}
                          </p>
                          <p className="line-clamp-1 text-xs text-slate-500">
                            {p.professionalTitle}
                          </p>
                        </TableCell>
                        <TableCell className="whitespace-nowrap">
                          <div className="flex flex-wrap items-center gap-1.5">
                            <span className="font-mono text-xs text-slate-700 tabular-nums">
                              {formatDate(p.licenseIssuedDate)} →{' '}
                              {p.licenseExpiryDate
                                ? formatDate(p.licenseExpiryDate)
                                : 'Vô thời hạn'}
                            </span>
                            {expiry.status === 'expired' && (
                              <Badge variant="danger" withDot>
                                Hết hạn GPHN
                              </Badge>
                            )}
                            {expiry.status === 'expiring_soon' && (
                              <Badge variant="draft" withDot>
                                Còn {expiry.daysRemaining} ngày
                              </Badge>
                            )}
                          </div>
                        </TableCell>
                        <TableCell className="whitespace-nowrap text-[12.5px]">
                          {p.canConcludeKsk ? (
                            <span className="font-semibold text-[#0F766E]">
                              Được ký Kết luận
                            </span>
                          ) : (
                            <span className="text-slate-500">Khám chuyên môn</span>
                          )}
                        </TableCell>
                        <TableCell className="max-w-xs text-[12.5px]">
                          {p.specialties.length === 0 ? (
                            <span className="text-slate-400">Chưa phân công</span>
                          ) : (
                            <span
                              className="line-clamp-1 text-slate-700"
                              title={assignedSummary}
                            >
                              {assignedSummary}
                            </span>
                          )}
                        </TableCell>
                        <TableCell>
                          <Badge variant={p.isActive ? 'active' : 'retired'} withDot>
                            {p.isActive ? 'Hoạt động' : 'Tạm ngưng'}
                          </Badge>
                        </TableCell>
                        <TableCell className="text-right whitespace-nowrap">
                          <div className="inline-flex items-center gap-1.5">
                            <Button
                              variant="secondary"
                              size="xs"
                              leftIcon={<GitBranch className="h-3.5 w-3.5" />}
                              onClick={() => setAssigningPractitioner(p)}
                            >
                              Phân công ({p.specialties.length})
                            </Button>
                            <Button
                              variant="outline"
                              size="xs"
                              leftIcon={<Edit3 className="h-3.5 w-3.5" />}
                              onClick={() => openEditModal(p)}
                            >
                              Sửa
                            </Button>
                          </div>
                        </TableCell>
                      </TableRow>
                    )
                  })
                )}
              </TableBody>
            </Table>
          )}
        </CardContent>

        <div className="flex items-center justify-between rounded-b-md border-t border-[#E2E8F0] bg-[#FAFBFC] px-4 py-2.5 text-xs text-slate-500">
          <span className="tabular-nums">
            Hiển thị <strong className="font-semibold text-slate-700">{practitioners.length}</strong>{' '}
            / <strong className="font-semibold text-slate-700">{stats.total}</strong> nhân sự hành nghề
          </span>
          <span className="font-mono text-[11.5px] text-slate-400">
            Danh sách người hành nghề
          </span>
        </div>
      </Card>

      <PractitionerFormModal
        isOpen={isFormOpen}
        onClose={() => setIsFormOpen(false)}
        editingPractitioner={editingPractitioner}
      />

      <PractitionerAssignmentsDrawer
        practitioner={assigningPractitioner}
        onClose={() => setAssigningPractitioner(null)}
      />
    </div>
  )
}

import {
  AlertTriangle,
  Award,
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
  CardDescription,
  CardHeader,
  CardTitle,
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

  const queryParams = useMemo(
    () => ({
      activeOnly: statusFilter === 'active' ? true : undefined,
      canConcludeKsk:
        concludeFilter === 'yes' ? true : concludeFilter === 'no' ? false : undefined,
      search: search.trim() || undefined,
    }),
    [statusFilter, concludeFilter, search],
  )

  const practitionersQuery = usePractitionersQuery(queryParams)
  const practitioners = practitionersQuery.data ?? []

  const openCreateModal = () => {
    setEditingPractitioner(null)
    setIsFormOpen(true)
  }

  const openEditModal = (practitioner: PractitionerDto) => {
    setEditingPractitioner(practitioner)
    setIsFormOpen(true)
  }

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-lg font-bold text-slate-900">
            Nhân sự Hành nghề &amp; Văn bản Phân công Chuyên khoa
          </h1>
          <p className="text-xs text-slate-500">
            Quản lý chứng chỉ / giấy phép hành nghề (GPHN), cờ ký Kết luận KSK và phân quyền chuyên
            khoa Lớp 2.
          </p>
        </div>
        <Button
          variant="primary"
          leftIcon={<Plus className="h-4 w-4" />}
          onClick={openCreateModal}
        >
          Thêm hồ sơ hành nghề
        </Button>
      </div>

      <Card>
        <CardHeader className="bg-slate-50/50">
          <div>
            <CardTitle>Danh sách nhân sự y tế</CardTitle>
            <CardDescription>Tổng số hiển thị: {practitioners.length} hồ sơ</CardDescription>
          </div>

          <div className="flex w-full flex-col gap-2.5 sm:w-auto sm:flex-row sm:items-center">
            <div className="w-full sm:w-64">
              <Input
                placeholder="Tìm mã NS, họ tên, số GPHN..."
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                leftElement={<Search className="h-4 w-4" />}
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
            <div className="w-full sm:w-40">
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
        </CardHeader>

        <CardContent className="p-0">
          {practitionersQuery.isLoading ? (
            <div className="p-6">
              <PageLoader message="Đang tải danh sách nhân sự hành nghề..." />
            </div>
          ) : practitionersQuery.isError ? (
            <div className="p-5">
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
                  <TableHead>Mã NS</TableHead>
                  <TableHead>Họ tên / Tài khoản</TableHead>
                  <TableHead>Chức danh &amp; Số GPHN</TableHead>
                  <TableHead>Hiệu lực GPHN</TableHead>
                  <TableHead>Ký kết luận KSK</TableHead>
                  <TableHead>Chuyên khoa phân công</TableHead>
                  <TableHead>Trạng thái</TableHead>
                  <TableHead className="text-right">Thao tác</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {practitioners.length === 0 ? (
                  <EmptyTableState
                    colSpan={8}
                    title="Chưa có hồ sơ nhân sự phù hợp"
                    description="Hãy thử thay đổi bộ lọc hoặc tạo mới hồ sơ hành nghề."
                  />
                ) : (
                  practitioners.map((p) => {
                    const expiry = getLicenseExpiryStatus(p.licenseExpiryDate)
                    return (
                      <TableRow key={p.id}>
                        <TableCell className="font-mono text-xs font-semibold text-teal-800">
                          {p.practitionerCode}
                        </TableCell>
                        <TableCell>
                          <p className="font-semibold text-slate-900">{p.fullName}</p>
                          <p className="text-xs text-slate-500">
                            {p.username ? (
                              <>
                                TK: <span className="font-mono">{p.username}</span>
                              </>
                            ) : (
                              'Chưa gắn tài khoản'
                            )}
                          </p>
                        </TableCell>
                        <TableCell>
                          <p className="text-xs font-medium text-slate-800">
                            {p.professionalTitle}
                          </p>
                          <p className="font-mono text-xs text-slate-500">{p.licenseNumber}</p>
                        </TableCell>
                        <TableCell>
                          <div className="space-y-1 text-xs">
                            <p className="text-slate-600">
                              Cấp: {formatDate(p.licenseIssuedDate)}
                            </p>
                            <div className="flex flex-wrap items-center gap-1.5">
                              <span className="font-medium text-slate-800">
                                Hết hạn:{' '}
                                {p.licenseExpiryDate
                                  ? formatDate(p.licenseExpiryDate)
                                  : 'Vô thời hạn'}
                              </span>
                              {expiry.status === 'expired' && (
                                <Badge variant="danger">
                                  <AlertTriangle className="h-3 w-3" />
                                  Đã hết hạn
                                </Badge>
                              )}
                              {expiry.status === 'expiring_soon' && (
                                <Badge variant="draft">
                                  <AlertTriangle className="h-3 w-3" />
                                  Còn {expiry.daysRemaining} ngày
                                </Badge>
                              )}
                            </div>
                          </div>
                        </TableCell>
                        <TableCell>
                          {p.canConcludeKsk ? (
                            <Badge variant="teal">
                              <Award className="h-3 w-3" />
                              Được ký KL
                            </Badge>
                          ) : (
                            <span className="text-xs text-slate-400">Không</span>
                          )}
                        </TableCell>
                        <TableCell>
                          {p.specialties.length === 0 ? (
                            <span className="text-xs text-slate-400">Chưa phân công</span>
                          ) : (
                            <div className="flex max-w-xs flex-wrap gap-1">
                              {p.specialties.map((s) => (
                                <Badge
                                  key={s.id}
                                  variant={!s.specialtyIsLeaf ? 'teal' : 'info'}
                                  title={`QĐ: ${s.assignmentDecisionNo}`}
                                >
                                  {s.specialtyName}
                                  {!s.specialtyIsLeaf ? ' (8 mục a–h)' : ''}
                                </Badge>
                              ))}
                            </div>
                          )}
                        </TableCell>
                        <TableCell>
                          <Badge variant={p.isActive ? 'active' : 'retired'}>
                            {p.isActive ? 'Hoạt động' : 'Tạm ngưng'}
                          </Badge>
                        </TableCell>
                        <TableCell className="text-right">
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

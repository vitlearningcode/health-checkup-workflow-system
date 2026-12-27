import { ArrowRight, Edit2, History, Plus, Search, UserPlus } from 'lucide-react'
import { useMemo, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { extractApiErrorMessage } from '../../shared/api/problemDetails'
import {
  Alert,
  Badge,
  Button,
  Card,
  CardFooter,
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
import {
  CASE_BILLING_STATUSES,
  CASE_BILLING_STATUS_LABELS,
  EXAM_CASE_STATUSES,
  EXAM_CASE_STATUS_LABELS,
  EXAM_MODES,
  EXAM_MODE_LABELS,
  EXAM_PURPOSE_LABELS,
  EXAM_PURPOSE_TYPES,
  PATIENT_GENDER_LABELS,
  getBillingStatusBadgeVariant,
  getExamCaseStatusBadgeVariant,
} from '../../shared/constants/domain'
import { cn } from '../../shared/utils/cn'
import { formatCurrencyVnd, formatDate, formatDateTime } from '../../shared/utils/format'
import { useDebouncedValue } from '../../shared/utils/useDebouncedValue'
import { PatientFormModal } from './components/PatientFormModal'
import { useExamCasesQuery, usePatientsQuery } from './hooks'
import { formatFullAddress } from './schemas'
import type { PatientDto } from './types'

type ActiveTab = 'cases' | 'patients'

export function ReceptionPage() {
  const navigate = useNavigate()
  const [activeTab, setActiveTab] = useState<ActiveTab>('cases')

  // Cases filters
  const [caseSearch, setCaseSearch] = useState('')
  const [statusFilter, setStatusFilter] = useState('')
  const [examModeFilter, setExamModeFilter] = useState('')
  const [purposeFilter, setPurposeFilter] = useState('')
  const [billingFilter, setBillingFilter] = useState('')
  const debouncedCaseSearch = useDebouncedValue(caseSearch, 250)

  // Patients filters
  const [patientSearch, setPatientSearch] = useState('')
  const debouncedPatientSearch = useDebouncedValue(patientSearch, 250)
  const [isPatientModalOpen, setIsPatientModalOpen] = useState(false)
  const [editingPatient, setEditingPatient] = useState<PatientDto | null>(null)

  const casesQuery = useExamCasesQuery({
    status: statusFilter || undefined,
    examMode: examModeFilter || undefined,
    purposeType: purposeFilter || undefined,
    billingStatus: billingFilter || undefined,
    search: debouncedCaseSearch.trim() || undefined,
  })

  const patientsQuery = usePatientsQuery(
    { search: debouncedPatientSearch.trim() || undefined },
    activeTab === 'patients',
  )

  const cases = useMemo(() => casesQuery.data ?? [], [casesQuery.data])
  const patients = useMemo(() => patientsQuery.data ?? [], [patientsQuery.data])

  const summary = useMemo(() => {
    const waitingPaymentCount = cases.filter(
      (c) => c.status === 'REGISTERED' && c.billingStatus === 'UNPAID',
    ).length
    const inProgressCount = cases.filter((c) => c.status === 'IN_PROGRESS').length
    const readyCount = cases.filter((c) => c.status === 'READY_FOR_CONCLUSION').length
    return {
      total: cases.length,
      waitingPaymentCount,
      inProgressCount,
      readyCount,
    }
  }, [cases])

  const openCreatePatient = () => {
    setEditingPatient(null)
    setIsPatientModalOpen(true)
  }

  const openEditPatient = (patient: PatientDto) => {
    setEditingPatient(patient)
    setIsPatientModalOpen(true)
  }

  return (
    <div className="space-y-4">
      {/* Page Header */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <span className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            VẬN HÀNH KSK · TIẾP ĐÓN
          </span>
          <h1 className="mt-1 text-xl font-bold tracking-tight text-slate-900">
            Tiếp nhận &amp; Hồ sơ Khám sức khỏe
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            Tra cứu hồ sơ KSK cá nhân/khám đoàn, quản lý danh bạ bệnh nhân và khai tiền sử 22 câu
            Mẫu số 03.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <Button
            variant="outline"
            size="sm"
            leftIcon={<UserPlus className="h-3.5 w-3.5" />}
            onClick={openCreatePatient}
          >
            Thêm bệnh nhân
          </Button>
          <Button
            variant="primary"
            size="sm"
            leftIcon={<Plus className="h-3.5 w-3.5" />}
            onClick={() => navigate('/reception/new')}
          >
            Tiếp nhận cá nhân mới
          </Button>
        </div>
      </div>

      {/* Unified 4-cell Summary Strip */}
      <div className="grid grid-cols-1 divide-y divide-slate-200 rounded-md border border-[#E2E8F0] bg-white sm:grid-cols-2 sm:divide-y-0 lg:grid-cols-4 lg:divide-x">
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Hồ sơ đang hiển thị</p>
          <p className="mt-1 font-mono text-[15px] font-semibold text-slate-900 tabular-nums">
            {summary.total} hồ sơ
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Chờ thanh toán đầu vào</p>
          <p className="mt-1 font-mono text-[15px] font-semibold text-amber-700 tabular-nums">
            {summary.waitingPaymentCount} hồ sơ
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Đang khám tại các trạm</p>
          <p className="mt-1 font-mono text-[15px] font-semibold text-[#0F766E] tabular-nums">
            {summary.inProgressCount} hồ sơ
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Sẵn sàng kết luận</p>
          <p className="mt-1 font-mono text-[15px] font-semibold text-emerald-700 tabular-nums">
            {summary.readyCount} hồ sơ
          </p>
        </div>
      </div>

      {/* Segmented Tabs */}
      <div className="flex items-center gap-1 border-b border-[#E2E8F0]">
        <button
          type="button"
          onClick={() => setActiveTab('cases')}
          className={cn(
            'relative -mb-px border-b-2 px-4 py-2 text-[13px] font-medium transition-colors',
            activeTab === 'cases'
              ? 'border-[#0F766E] font-semibold text-[#0F766E]'
              : 'border-transparent text-slate-600 hover:text-slate-900',
          )}
        >
          Hồ sơ tiếp nhận
        </button>
        <button
          type="button"
          onClick={() => setActiveTab('patients')}
          className={cn(
            'relative -mb-px border-b-2 px-4 py-2 text-[13px] font-medium transition-colors',
            activeTab === 'patients'
              ? 'border-[#0F766E] font-semibold text-[#0F766E]'
              : 'border-transparent text-slate-600 hover:text-slate-900',
          )}
        >
          Danh bạ bệnh nhân
        </button>
      </div>

      {activeTab === 'cases' ? (
        <>
          {/* Filter Toolbar */}
          <div className="grid grid-cols-1 gap-2.5 rounded-md border border-[#E2E8F0] bg-white p-3 sm:grid-cols-2 lg:grid-cols-5">
            <Input
              placeholder="Tìm mã hồ sơ, CCCD, họ tên..."
              value={caseSearch}
              onChange={(e) => setCaseSearch(e.target.value)}
              leftElement={<Search className="h-3.5 w-3.5" />}
            />
            <Select
              aria-label="Lọc trạng thái hồ sơ"
              value={statusFilter}
              onChange={(e) => setStatusFilter(e.target.value)}
              options={[
                { value: '', label: 'Tất cả trạng thái' },
                ...EXAM_CASE_STATUSES.map((s) => ({
                  value: s,
                  label: EXAM_CASE_STATUS_LABELS[s],
                })),
              ]}
            />
            <Select
              aria-label="Lọc chế độ khám"
              value={examModeFilter}
              onChange={(e) => setExamModeFilter(e.target.value)}
              options={[
                { value: '', label: 'Tất cả hình thức' },
                ...EXAM_MODES.map((m) => ({
                  value: m,
                  label: EXAM_MODE_LABELS[m],
                })),
              ]}
            />
            <Select
              aria-label="Lọc mục đích khám"
              value={purposeFilter}
              onChange={(e) => setPurposeFilter(e.target.value)}
              options={[
                { value: '', label: 'Tất cả mục đích' },
                ...EXAM_PURPOSE_TYPES.map((p) => ({
                  value: p,
                  label: EXAM_PURPOSE_LABELS[p],
                })),
              ]}
            />
            <Select
              aria-label="Lọc trạng thái thanh toán"
              value={billingFilter}
              onChange={(e) => setBillingFilter(e.target.value)}
              options={[
                { value: '', label: 'Tất cả thanh toán' },
                ...CASE_BILLING_STATUSES.map((b) => ({
                  value: b,
                  label: CASE_BILLING_STATUS_LABELS[b],
                })),
              ]}
            />
          </div>

          {/* Cases Table */}
          {casesQuery.isLoading ? (
            <PageLoader message="Đang tải danh sách hồ sơ KSK..." />
          ) : casesQuery.isError ? (
            <Alert
              variant="error"
              title="Không tải được danh sách hồ sơ"
              action={
                <Button variant="outline" size="xs" onClick={() => void casesQuery.refetch()}>
                  Thử lại
                </Button>
              }
            >
              {extractApiErrorMessage(casesQuery.error)}
            </Alert>
          ) : (
            <Card>
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>Mã hồ sơ / Thời gian</TableHead>
                    <TableHead>Người khám &amp; CCCD</TableHead>
                    <TableHead>Hình thức &amp; Gói khám</TableHead>
                    <TableHead className="text-right">Tổng chi phí</TableHead>
                    <TableHead className="hidden 2xl:table-cell">Thanh toán</TableHead>
                    <TableHead>Trạng thái hồ sơ</TableHead>
                    <TableHead className="text-right">Thao tác</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {cases.length === 0 ? (
                    <EmptyTableState
                      colSpan={7}
                      title="Chưa có hồ sơ khám phù hợp"
                      description="Thử thay đổi bộ lọc hoặc bấm Tiếp nhận cá nhân mới để tạo hồ sơ."
                      action={
                        <Button
                          variant="primary"
                          size="xs"
                          onClick={() => navigate('/reception/new')}
                        >
                          Tiếp nhận cá nhân mới
                        </Button>
                      }
                    />
                  ) : (
                    cases.map((item) => (
                      <TableRow key={item.id}>
                        <TableCell className="whitespace-nowrap">
                          <Link
                            to={`/reception/cases/${item.id}`}
                            className="block font-mono text-[12px] font-semibold text-[#0F766E] hover:underline"
                          >
                            {item.caseCode}
                          </Link>
                          <p className="font-mono text-[11px] text-slate-400 tabular-nums">
                            {formatDateTime(item.registeredAt)}
                          </p>
                        </TableCell>
                        <TableCell className="max-w-[180px]">
                          <p className="truncate font-medium text-slate-900">{item.patientFullName}</p>
                          <p className="truncate font-mono text-[11.5px] text-slate-500 tabular-nums">
                            {item.citizenId}
                            <span className="mx-1 text-slate-300">·</span>
                            {PATIENT_GENDER_LABELS[item.gender]}
                          </p>
                        </TableCell>
                        <TableCell className="max-w-[200px]">
                          <p className="truncate font-medium text-slate-800">
                            {item.servicePackageName ?? 'Khám lẻ theo yêu cầu'}
                          </p>
                          <p className="truncate text-[11.5px] text-slate-500">
                            {EXAM_MODE_LABELS[item.examMode]}
                            <span className="mx-1 text-slate-300">·</span>
                            {EXAM_PURPOSE_LABELS[item.purposeType]}
                          </p>
                        </TableCell>
                        <TableCell className="text-right whitespace-nowrap">
                          <p className="font-mono text-[12.5px] font-semibold text-slate-900 tabular-nums">
                            {formatCurrencyVnd(item.totalAmount)}
                          </p>
                          <p className="text-[11px] font-medium text-slate-500 2xl:hidden">
                            {CASE_BILLING_STATUS_LABELS[item.billingStatus]}
                          </p>
                        </TableCell>
                        <TableCell className="hidden 2xl:table-cell">
                          <Badge
                            variant={getBillingStatusBadgeVariant(item.billingStatus)}
                            withDot
                          >
                            {CASE_BILLING_STATUS_LABELS[item.billingStatus]}
                          </Badge>
                        </TableCell>
                        <TableCell>
                          <Badge variant={getExamCaseStatusBadgeVariant(item.status)} withDot>
                            {EXAM_CASE_STATUS_LABELS[item.status]}
                          </Badge>
                        </TableCell>
                        <TableCell className="text-right whitespace-nowrap">
                          <Link
                            to={`/reception/cases/${item.id}`}
                            className="inline-flex items-center gap-1 rounded-md border border-[#E2E8F0] bg-white px-2.5 py-1 text-xs font-medium text-slate-700 transition-colors hover:border-[#0F766E] hover:text-[#0F766E]"
                          >
                            Chi tiết
                            <ArrowRight className="h-3 w-3" />
                          </Link>
                        </TableCell>
                      </TableRow>
                    ))
                  )}
                </TableBody>
              </Table>
              <CardFooter>
                <span className="tabular-nums">Hiển thị {cases.length} hồ sơ KSK</span>
                <span className="text-[11px] text-slate-400">
                  Mới nhất ở trên
                </span>
              </CardFooter>
            </Card>
          )}
        </>
      ) : (
        <>
          {/* Patients Search Toolbar */}
          <div className="flex flex-wrap items-center justify-between gap-2.5 rounded-md border border-[#E2E8F0] bg-white p-3">
            <div className="w-full max-w-md">
              <Input
                placeholder="Tra cứu theo CCCD 12 số, họ tên hoặc SĐT..."
                value={patientSearch}
                onChange={(e) => setPatientSearch(e.target.value)}
                leftElement={<Search className="h-3.5 w-3.5" />}
              />
            </div>
            <Button
              variant="primary"
              size="sm"
              leftIcon={<UserPlus className="h-3.5 w-3.5" />}
              onClick={openCreatePatient}
            >
              Tạo bệnh nhân mới
            </Button>
          </div>

          {patientsQuery.isLoading ? (
            <PageLoader message="Đang tải danh bạ bệnh nhân..." />
          ) : patientsQuery.isError ? (
            <Alert
              variant="error"
              title="Không tải được danh bạ bệnh nhân"
              action={
                <Button variant="outline" size="xs" onClick={() => void patientsQuery.refetch()}>
                  Thử lại
                </Button>
              }
            >
              {extractApiErrorMessage(patientsQuery.error)}
            </Alert>
          ) : (
            <Card>
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>Họ và tên</TableHead>
                    <TableHead>Định danh &amp; Ngày sinh</TableHead>
                    <TableHead>Điện thoại</TableHead>
                    <TableHead>Địa chỉ cư trú (2 cấp)</TableHead>
                    <TableHead>Nghề nghiệp / Đơn vị</TableHead>
                    <TableHead className="text-right">Thao tác</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {patients.length === 0 ? (
                    <EmptyTableState
                      colSpan={6}
                      title="Không tìm thấy bệnh nhân phù hợp"
                      description="Thử tìm theo CCCD 12 số khác hoặc tạo mới hồ sơ bệnh nhân."
                    />
                  ) : (
                    patients.map((pat) => (
                      <TableRow key={pat.id}>
                        <TableCell>
                          <p className="font-medium text-slate-900">{pat.fullName}</p>
                          <p className="text-[11.5px] text-slate-500">
                            {PATIENT_GENDER_LABELS[pat.gender]}
                            {pat.bloodType ? ` · Nhóm máu ${pat.bloodType}` : ''}
                          </p>
                        </TableCell>
                        <TableCell className="whitespace-nowrap">
                          <p className="font-mono text-[12px] font-medium text-slate-900 tabular-nums">
                            {pat.citizenId}
                          </p>
                          <p className="font-mono text-[11px] text-slate-500 tabular-nums">
                            {pat.citizenIdType} · {formatDate(pat.dateOfBirth)}
                          </p>
                        </TableCell>
                        <TableCell className="font-mono text-[12px] text-slate-700 tabular-nums">
                          {pat.phoneNumber ?? '—'}
                        </TableCell>
                        <TableCell className="max-w-[260px]">
                          <p
                            className="truncate text-[12.5px] text-slate-700"
                            title={formatFullAddress(
                              pat.currentStreetAddress,
                              pat.currentWard,
                              pat.currentProvince,
                            )}
                          >
                            {formatFullAddress(
                              pat.currentStreetAddress,
                              pat.currentWard,
                              pat.currentProvince,
                            )}
                          </p>
                        </TableCell>
                        <TableCell className="max-w-[200px]">
                          <p className="truncate text-[12.5px] text-slate-700">
                            {pat.occupation ?? '—'}
                          </p>
                          {pat.workplaceName && (
                            <p className="truncate text-[11.5px] text-slate-500">
                              {pat.workplaceName}
                            </p>
                          )}
                        </TableCell>
                        <TableCell className="text-right whitespace-nowrap">
                          <div className="inline-flex items-center gap-1.5">
                            <Link
                              to={`/patients/${pat.id}/history`}
                              className="inline-flex h-7 items-center gap-1 rounded-md border border-[#E2E8F0] bg-white px-2 text-xs font-medium text-slate-700 transition-colors hover:border-[#0F766E] hover:text-[#0F766E]"
                            >
                              <History className="h-3 w-3" />
                              Lịch sử KSK
                            </Link>
                            <Button
                              variant="outline"
                              size="xs"
                              leftIcon={<Edit2 className="h-3 w-3" />}
                              onClick={() => openEditPatient(pat)}
                            >
                              Sửa
                            </Button>
                            <Button
                              variant="secondary"
                              size="xs"
                              onClick={() => navigate(`/reception/new?patientId=${pat.id}`)}
                            >
                              Tiếp nhận
                            </Button>
                          </div>
                        </TableCell>
                      </TableRow>
                    ))
                  )}
                </TableBody>
              </Table>
              <CardFooter>
                <span className="tabular-nums">Hiển thị {patients.length} bệnh nhân</span>
                <span className="font-mono text-[11px] text-slate-400">
                  Tối đa 200 kết quả mới nhất
                </span>
              </CardFooter>
            </Card>
          )}
        </>
      )}

      <PatientFormModal
        isOpen={isPatientModalOpen}
        onClose={() => setIsPatientModalOpen(false)}
        editingPatient={editingPatient}
        initialSearchText={patientSearch}
      />
    </div>
  )
}

import { Layers, RefreshCw, Search, Stethoscope } from 'lucide-react'
import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { useAuth } from '../../app/useAuth'
import { extractApiErrorMessage } from '../../shared/api/problemDetails'
import {
  Alert,
  Badge,
  Button,
  Card,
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
  EXAM_CASE_STATUS_LABELS,
  HEALTH_CLASSIFICATION_LABELS,
  PATIENT_GENDER_LABELS,
  STATION_ORDER_SOURCE_LABELS,
  STATION_STATUSES,
  STATION_STATUS_LABELS,
  getExamCaseStatusBadgeVariant,
  getStationStatusBadgeVariant,
  type HealthClassification,
} from '../../shared/constants/domain'
import { calculateAgeYears, formatDateTime } from '../../shared/utils/format'
import { useDebouncedValue } from '../../shared/utils/useDebouncedValue'
import { useSpecialtiesQuery } from '../iam/hooks'
import { useClinicalStationsQueueQuery } from './hooks'

export function ClinicalStationsPage() {
  const { isAdmin, practitioner, authorizedLeafSpecialties } = useAuth()
  const [specialtyFilter, setSpecialtyFilter] = useState('')
  const [statusFilter, setStatusFilter] = useState('')
  const [searchInput, setSearchInput] = useState('')
  const debouncedSearch = useDebouncedValue(searchInput, 300)

  const specialtiesQuery = useSpecialtiesQuery({ onlyLeaf: true, activeOnly: true }, isAdmin)

  const hasNoiAuthority =
    isAdmin ||
    Boolean(practitioner?.assignedSpecialties.some((s) => s.code === 'NOI'))

  const baseQueueQuery = useClinicalStationsQueueQuery(
    debouncedSearch.trim() ? { search: debouncedSearch.trim() } : undefined,
  )

  const filteredQueueQuery = useClinicalStationsQueueQuery({
    specialtyId: specialtyFilter || undefined,
    stationStatus: statusFilter || undefined,
    search: debouncedSearch.trim() || undefined,
  })

  const specialtyOptions = useMemo(() => {
    if (isAdmin) {
      return (specialtiesQuery.data ?? []).map((s) => ({
        value: s.id,
        label: `${s.name} (${s.code})`,
      }))
    }
    return authorizedLeafSpecialties.map((s) => ({
      value: s.specialtyId,
      label: `${s.name} (${s.code})`,
    }))
  }, [isAdmin, specialtiesQuery.data, authorizedLeafSpecialties])

  const summaryStats = useMemo(() => {
    const items = baseQueueQuery.data ?? []
    let pending = 0
    let inProgress = 0
    let done = 0
    const noiCountByCase = new Map<string, number>()

    for (const item of items) {
      if (item.stationStatus === 'PENDING') pending += 1
      else if (item.stationStatus === 'IN_PROGRESS') inProgress += 1
      else done += 1

      if (item.specialtyCode.startsWith('NOI_')) {
        noiCountByCase.set(item.examCaseId, (noiCountByCase.get(item.examCaseId) ?? 0) + 1)
      }
    }

    return {
      total: items.length,
      pending,
      inProgress,
      done,
      noiCountByCase,
    }
  }, [baseQueueQuery.data])

  const rows = filteredQueueQuery.data ?? []

  return (
    <div className="space-y-4">
      {/* Header */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <p className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            KHÁM LÂM SÀNG SONG SONG · BẢO VỆ 2 LỚP GPHN
          </p>
          <h1 className="mt-0.5 text-xl font-bold tracking-tight text-slate-900">
            Hàng đợi Khám chuyên khoa
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            Tự động lọc theo các chuyên khoa lá bác sĩ được phân công. Hỗ trợ biểu mẫu động, miễn
            khám, mở lại trạm và khám gom 8 mục Nội khoa (a–h).
          </p>
        </div>

        <Button
          variant="outline"
          size="sm"
          leftIcon={<RefreshCw className="h-3.5 w-3.5" />}
          isLoading={filteredQueueQuery.isFetching || baseQueueQuery.isFetching}
          onClick={() => {
            void filteredQueueQuery.refetch()
            void baseQueueQuery.refetch()
          }}
        >
          Làm mới hàng đợi
        </Button>
      </div>

      {/* Unified Summary Strip */}
      <div className="grid grid-cols-1 divide-y divide-[#E2E8F0] rounded-md border border-[#E2E8F0] bg-white sm:grid-cols-2 sm:divide-y-0 lg:grid-cols-4 lg:divide-x">
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Tổng trạm trong hàng đợi</p>
          <p className="mt-1 font-mono text-lg font-semibold text-slate-900 tabular-nums">
            {summaryStats.total}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Chờ khám (PENDING)</p>
          <p className="mt-1 font-mono text-lg font-semibold text-amber-700 tabular-nums">
            {summaryStats.pending}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Đang khám (IN_PROGRESS)</p>
          <p className="mt-1 font-mono text-lg font-semibold text-[#0F766E] tabular-nums">
            {summaryStats.inProgress}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Đã xong / Miễn (COMPLETED · EXEMPTED)</p>
          <p className="mt-1 font-mono text-lg font-semibold text-emerald-700 tabular-nums">
            {summaryStats.done}
          </p>
        </div>
      </div>

      {/* Filter Bar */}
      <div className="grid grid-cols-1 gap-2.5 rounded-md border border-[#E2E8F0] bg-white px-3.5 py-2.5 md:grid-cols-12">
        <div className="md:col-span-4">
          <Select
            aria-label="Lọc theo chuyên khoa"
            value={specialtyFilter}
            onChange={(e) => setSpecialtyFilter(e.target.value)}
            options={[
              { value: '', label: 'Tất cả chuyên khoa được phân công' },
              ...specialtyOptions,
            ]}
          />
        </div>
        <div className="md:col-span-3">
          <Select
            aria-label="Lọc theo trạng thái trạm"
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value)}
            options={[
              { value: '', label: 'Tất cả trạng thái trạm' },
              ...STATION_STATUSES.map((st) => ({
                value: st,
                label: `${STATION_STATUS_LABELS[st]} (${st})`,
              })),
            ]}
          />
        </div>
        <div className="md:col-span-5">
          <Input
            value={searchInput}
            onChange={(e) => setSearchInput(e.target.value)}
            placeholder="Tìm mã hồ sơ, CCCD, họ tên người khám..."
            aria-label="Tìm kiếm trạm khám"
            leftElement={<Search className="h-3.5 w-3.5" />}
          />
        </div>
      </div>

      {filteredQueueQuery.isError && (
        <Alert variant="error" title="Không tải được hàng đợi khám chuyên khoa">
          {extractApiErrorMessage(filteredQueueQuery.error)}
        </Alert>
      )}

      {/* High-density Table */}
      <Card>
        {filteredQueueQuery.isLoading ? (
          <PageLoader message="Đang tải hàng đợi trạm khám chuyên khoa..." />
        ) : (
          <>
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead className="w-11">STT</TableHead>
                  <TableHead>Mã hồ sơ</TableHead>
                  <TableHead>Người khám</TableHead>
                  <TableHead>Chuyên khoa</TableHead>
                  <TableHead>Nguồn · Yêu cầu</TableHead>
                  <TableHead>Trạng thái trạm</TableHead>
                  <TableHead>Phân loại / Cảnh báo</TableHead>
                  <TableHead className="text-right">Thao tác</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {rows.length === 0 ? (
                  <EmptyTableState
                    colSpan={8}
                    title="Không có trạm khám phù hợp"
                    description="Tài khoản chưa được phân công chuyên khoa phù hợp hoặc không có hồ sơ đang mở."
                  />
                ) : (
                  rows.map((item, idx) => {
                    const age = calculateAgeYears(item.dateOfBirth)
                    const noiCount = summaryStats.noiCountByCase.get(item.examCaseId) ?? 0
                    const showBatchNoi =
                      hasNoiAuthority && item.specialtyCode.startsWith('NOI_') && noiCount >= 2
                    const clsLabel =
                      item.specialtyClassification &&
                      item.specialtyClassification >= 1 &&
                      item.specialtyClassification <= 5
                        ? HEALTH_CLASSIFICATION_LABELS[
                            item.specialtyClassification as HealthClassification
                          ]
                        : null

                    return (
                      <TableRow key={item.stationId}>
                        <TableCell className="font-mono text-xs text-slate-400 tabular-nums">
                          {String(idx + 1).padStart(2, '0')}
                        </TableCell>
                        <TableCell>
                          <div className="space-y-1">
                            <p className="font-mono text-[12px] font-semibold text-slate-900">
                              {item.caseCode}
                            </p>
                            <Badge variant={getExamCaseStatusBadgeVariant(item.caseStatus)} withDot>
                              {EXAM_CASE_STATUS_LABELS[item.caseStatus]}
                            </Badge>
                          </div>
                        </TableCell>
                        <TableCell>
                          <p className="font-semibold text-slate-900">{item.patientFullName}</p>
                          <p className="font-mono text-[11.5px] text-slate-500 tabular-nums">
                            {PATIENT_GENDER_LABELS[item.gender]}
                            {age !== null ? ` · ${age}t` : ''} · {item.citizenId}
                          </p>
                        </TableCell>
                        <TableCell>
                          <p className="font-mono text-[11.5px] font-medium text-slate-900">
                            {item.specialtyCode}
                          </p>
                          <p className="text-[13px] text-slate-700">{item.specialtyName}</p>
                        </TableCell>
                        <TableCell>
                          <div className="space-y-0.5 text-xs text-slate-600">
                            <p>
                              {item.orderSource === 'DOCTOR_SUPPLEMENTAL' ? (
                                <span className="inline-block rounded-sm border border-[#E2E8F0] bg-[#FAFBFC] px-1.5 py-0.5 text-[11px] font-medium text-slate-700">
                                  Chỉ định bổ sung
                                </span>
                              ) : (
                                STATION_ORDER_SOURCE_LABELS[item.orderSource]
                              )}
                            </p>
                            <p className="text-[11px] text-slate-400">
                              {item.isRequired ? 'Bắt buộc' : 'Tùy chọn'}
                              {item.allowExemption ? ' · Cho phép miễn' : ''}
                            </p>
                          </div>
                        </TableCell>
                        <TableCell>
                          <div className="space-y-0.5">
                            <Badge variant={getStationStatusBadgeVariant(item.stationStatus)} withDot>
                              {STATION_STATUS_LABELS[item.stationStatus]}
                            </Badge>
                            {item.completedAt && (
                              <p className="font-mono text-[10.5px] text-slate-400 tabular-nums">
                                {formatDateTime(item.completedAt)}
                              </p>
                            )}
                          </div>
                        </TableCell>
                        <TableCell>
                          <div className="flex flex-wrap items-center gap-1.5">
                            {clsLabel ? (
                              <span className="font-mono text-xs font-semibold text-slate-800">
                                {clsLabel}
                              </span>
                            ) : (
                              <span className="text-xs text-slate-400">—</span>
                            )}
                            {item.hasAbnormalFinding && (
                              <Badge variant="danger" withDot>
                                Bất thường
                              </Badge>
                            )}
                          </div>
                        </TableCell>
                        <TableCell className="text-right">
                          <div className="flex flex-wrap items-center justify-end gap-1.5">
                            {showBatchNoi && (
                              <Link
                                to={`/clinical-stations/${item.examCaseId}/internal-medicine`}
                                className="inline-flex h-7 items-center gap-1 rounded-md border border-[#0F766E]/30 bg-[#F0FDFA] px-2 text-[11.5px] font-semibold text-[#0F766E] transition-colors hover:bg-teal-100/70"
                              >
                                <Layers className="h-3 w-3" />
                                Khám gom Nội (a–h)
                              </Link>
                            )}
                            <Link
                              to={`/clinical-stations/${item.examCaseId}/stations/${item.stationId}`}
                              className="inline-flex h-7 items-center gap-1 rounded-md border border-[#E2E8F0] bg-white px-2.5 text-[11.5px] font-semibold text-slate-800 transition-colors hover:border-[#0F766E] hover:text-[#0F766E]"
                            >
                              <Stethoscope className="h-3 w-3" />
                              {item.stationStatus === 'COMPLETED' ||
                              item.stationStatus === 'EXEMPTED'
                                ? 'Xem / Mở lại'
                                : 'Khám trạm'}
                            </Link>
                          </div>
                        </TableCell>
                      </TableRow>
                    )
                  })
                )}
              </TableBody>
            </Table>
            <div className="flex items-center justify-between border-t border-[#E2E8F0] bg-[#FAFBFC] px-4 py-2.5 text-xs text-slate-500">
              <span className="tabular-nums">
                Hiển thị <strong className="text-slate-700">{rows.length}</strong> /{' '}
                {summaryStats.total} trạm khám
              </span>
              <span className="font-mono text-[11px] text-slate-400">
                GET /api/v1/clinical-stations/queue
              </span>
            </div>
          </>
        )}
      </Card>
    </div>
  )
}

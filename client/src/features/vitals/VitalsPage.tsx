import { Activity, RefreshCw, Search } from 'lucide-react'
import { useMemo, useState } from 'react'
import { extractApiErrorMessage } from '../../shared/api/problemDetails'
import {
  Alert,
  Badge,
  Button,
  Card,
  EmptyTableState,
  Input,
  PageLoader,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '../../shared/components/ui'
import {
  EXAM_CASE_STATUS_LABELS,
  EXAM_PURPOSE_LABELS,
  HEALTH_CLASSIFICATION_LABELS,
  PATIENT_GENDER_LABELS,
  getExamCaseStatusBadgeVariant,
  type HealthClassification,
} from '../../shared/constants/domain'
import { cn } from '../../shared/utils/cn'
import { calculateAgeYears, formatDateTime } from '../../shared/utils/format'
import { useDebouncedValue } from '../../shared/utils/useDebouncedValue'
import { VitalSignsDrawer } from './components/VitalSignsDrawer'
import { useVitalsQueueQuery } from './hooks'
import type { GetVitalsQueueParams, VitalSignsQueueItemDto } from './types'

type QueueFilterTab = 'PENDING' | 'MEASURED' | 'ALL'

export function VitalsPage() {
  const [activeTab, setActiveTab] = useState<QueueFilterTab>('PENDING')
  const [searchInput, setSearchInput] = useState('')
  const debouncedSearch = useDebouncedValue(searchInput, 300)
  const [selectedItem, setSelectedItem] = useState<VitalSignsQueueItemDto | null>(null)

  const summaryQuery = useVitalsQueueQuery(
    debouncedSearch.trim() ? { search: debouncedSearch.trim() } : undefined,
  )

  const listParams = useMemo<GetVitalsQueueParams>(() => {
    const p: GetVitalsQueueParams = {}
    if (activeTab === 'PENDING') {
      p.pendingOnly = true
    } else if (activeTab === 'MEASURED') {
      p.measuredOnly = true
    }
    if (debouncedSearch.trim()) {
      p.search = debouncedSearch.trim()
    }
    return p
  }, [activeTab, debouncedSearch])

  const queueQuery = useVitalsQueueQuery(listParams)

  const summaryStats = useMemo(() => {
    const rows = summaryQuery.data ?? []
    let pending = 0
    let measured = 0
    let amended = 0
    for (const r of rows) {
      if (r.isMeasured) {
        measured += 1
      } else {
        pending += 1
      }
      if (r.caseStatus === 'AMENDED') {
        amended += 1
      }
    }
    return {
      total: rows.length,
      pending,
      measured,
      amended,
    }
  }, [summaryQuery.data])

  const rows = queueQuery.data ?? []

  return (
    <div className="space-y-4">
      {/* Header */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <p className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            TRẠM ĐIỀU DƯỠNG · THỂ LỰC &amp; SINH HIỆU
          </p>
          <h1 className="mt-0.5 text-xl font-bold tracking-tight text-slate-900">
            Đo thể lực &amp; Sinh hiệu
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            Ghi nhận chiều cao, cân nặng, BMI tự động, mạch, huyết áp, nhịp thở, nhiệt độ và phân
            loại thể lực.
          </p>
        </div>

        <Button
          variant="outline"
          size="sm"
          leftIcon={<RefreshCw className="h-3.5 w-3.5" />}
          isLoading={queueQuery.isFetching || summaryQuery.isFetching}
          onClick={() => {
            void queueQuery.refetch()
            void summaryQuery.refetch()
          }}
        >
          Làm mới hàng đợi
        </Button>
      </div>

      {/* Unified 4-cell Summary Strip */}
      <div className="grid grid-cols-1 divide-y divide-[#E2E8F0] rounded-md border border-[#E2E8F0] bg-white sm:grid-cols-2 sm:divide-y-0 lg:grid-cols-4 lg:divide-x">
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Tổng hồ sơ trong hàng đợi</p>
          <p className="mt-1 font-mono text-lg font-semibold text-slate-900 tabular-nums">
            {summaryStats.total}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Chờ đo sinh hiệu</p>
          <p className="mt-1 font-mono text-lg font-semibold text-amber-700 tabular-nums">
            {summaryStats.pending}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Đã đo sinh hiệu</p>
          <p className="mt-1 font-mono text-lg font-semibold text-emerald-700 tabular-nums">
            {summaryStats.measured}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Hồ sơ đang đính chính (AMENDED)</p>
          <p className="mt-1 font-mono text-lg font-semibold text-slate-900 tabular-nums">
            {summaryStats.amended}
          </p>
        </div>
      </div>

      {/* Filter Toolbar */}
      <div className="flex flex-wrap items-center justify-between gap-3 rounded-md border border-[#E2E8F0] bg-white px-3.5 py-2.5">
        <div className="inline-flex rounded-md border border-[#E2E8F0] bg-[#FAFBFC] p-0.5">
          {(
            [
              { key: 'PENDING', label: `Chờ đo (${summaryStats.pending})` },
              { key: 'MEASURED', label: `Đã đo (${summaryStats.measured})` },
              { key: 'ALL', label: `Tất cả (${summaryStats.total})` },
            ] as const
          ).map((tab) => {
            const active = activeTab === tab.key
            return (
              <button
                key={tab.key}
                type="button"
                onClick={() => setActiveTab(tab.key)}
                className={cn(
                  'rounded-sm px-3 py-1 text-xs font-medium transition-colors tabular-nums',
                  active
                    ? 'bg-white font-semibold text-[#0F766E] border border-[#E2E8F0]'
                    : 'border border-transparent text-slate-600 hover:text-slate-900',
                )}
              >
                {tab.label}
              </button>
            )
          })}
        </div>

        <div className="w-full sm:w-80">
          <Input
            value={searchInput}
            onChange={(e) => setSearchInput(e.target.value)}
            placeholder="Tìm mã hồ sơ, CCCD, họ tên..."
            aria-label="Tìm kiếm hồ sơ sinh hiệu"
            leftElement={<Search className="h-3.5 w-3.5" />}
          />
        </div>
      </div>

      {queueQuery.isError && (
        <Alert variant="error" title="Không tải được hàng đợi sinh hiệu">
          {extractApiErrorMessage(queueQuery.error)}
        </Alert>
      )}

      {/* High-density Table */}
      <Card>
        {queueQuery.isLoading ? (
          <PageLoader message="Đang tải hàng đợi trạm sinh hiệu..." />
        ) : (
          <>
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead className="w-11">STT</TableHead>
                  <TableHead>Mã hồ sơ &amp; Trạng thái</TableHead>
                  <TableHead>Người khám</TableHead>
                  <TableHead>Mục đích / Gói khám</TableHead>
                  <TableHead>Thể lực (Cao · Nặng · BMI)</TableHead>
                  <TableHead>Sinh hiệu (HA · Mạch · T°)</TableHead>
                  <TableHead>Phân loại &amp; Người đo</TableHead>
                  <TableHead className="text-right">Thao tác</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {rows.length === 0 ? (
                  <EmptyTableState
                    colSpan={8}
                    title={
                      activeTab === 'PENDING'
                        ? 'Không còn hồ sơ nào chờ đo sinh hiệu'
                        : 'Không có hồ sơ phù hợp bộ lọc'
                    }
                    description="Thử chuyển tab lọc hoặc xóa từ khóa tìm kiếm."
                  />
                ) : (
                  rows.map((item, idx) => {
                    const age = calculateAgeYears(item.dateOfBirth)
                    const v = item.vitalSigns
                    const bpHigh =
                      v?.systolicBp !== null &&
                      v?.systolicBp !== undefined &&
                      v?.diastolicBp !== null &&
                      v?.diastolicBp !== undefined &&
                      (v.systolicBp >= 140 || v.diastolicBp >= 90)
                    const classLabel =
                      v?.physicalClassification &&
                      v.physicalClassification >= 1 &&
                      v.physicalClassification <= 5
                        ? HEALTH_CLASSIFICATION_LABELS[
                            v.physicalClassification as HealthClassification
                          ]
                        : null

                    return (
                      <TableRow key={item.examCaseId}>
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
                          <p className="max-w-[200px] truncate text-[12.5px] text-slate-800">
                            {item.servicePackageName ?? EXAM_PURPOSE_LABELS[item.purposeType]}
                          </p>
                          <p className="font-mono text-[11px] text-slate-500 tabular-nums">
                            {formatDateTime(item.registeredAt)}
                          </p>
                        </TableCell>
                        <TableCell className="font-mono text-[12px] tabular-nums">
                          {v ? (
                            <div className="space-y-0.5">
                              <p className="text-slate-800">
                                {v.heightCm ?? '—'} cm · {v.weightKg ?? '—'} kg
                              </p>
                              <p className="text-[11.5px] font-semibold text-slate-900">
                                BMI: {v.bmi !== null ? v.bmi.toFixed(1) : '—'}
                              </p>
                            </div>
                          ) : (
                            <span className="text-slate-400">Chưa đo</span>
                          )}
                        </TableCell>
                        <TableCell className="font-mono text-[12px] tabular-nums">
                          {v ? (
                            <div className="space-y-0.5">
                              <p className={cn(bpHigh ? 'font-semibold text-red-700' : 'text-slate-800')}>
                                HA: {v.systolicBp ?? '—'}/{v.diastolicBp ?? '—'} mmHg
                              </p>
                              <p className="text-[11.5px] text-slate-600">
                                Mạch: {v.pulseRate ?? '—'} · T°: {v.temperatureC ?? '—'}°C
                              </p>
                            </div>
                          ) : (
                            <span className="text-slate-400">—</span>
                          )}
                        </TableCell>
                        <TableCell>
                          {v ? (
                            <div className="space-y-0.5">
                              <p className="text-xs font-semibold text-slate-800">
                                {classLabel ?? 'Chưa phân loại'}
                              </p>
                              <p className="max-w-[150px] truncate text-[11.5px] text-slate-500">
                                {v.recordedByName ?? v.recordedByCode ?? '—'}
                              </p>
                            </div>
                          ) : (
                            <span className="text-xs text-slate-400">Chờ thực hiện</span>
                          )}
                        </TableCell>
                        <TableCell className="text-right">
                          <Button
                            variant={item.isMeasured ? 'outline' : 'primary'}
                            size="xs"
                            leftIcon={<Activity className="h-3.5 w-3.5" />}
                            onClick={() => setSelectedItem(item)}
                          >
                            {item.isMeasured ? 'Cập nhật' : 'Đo sinh hiệu'}
                          </Button>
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
                {summaryStats.total} hồ sơ
              </span>
              <span className="font-mono text-[11px] text-slate-400">
                GET /api/v1/vitals/queue
              </span>
            </div>
          </>
        )}
      </Card>

      <VitalSignsDrawer queueItem={selectedItem} onClose={() => setSelectedItem(null)} />
    </div>
  )
}

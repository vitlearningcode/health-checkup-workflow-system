import { Ban, FlaskConical, RefreshCw, Search } from 'lucide-react'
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
  Select,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '../../shared/components/ui'
import {
  CLINICAL_ABNORMAL_FLAG_LABELS,
  DIAGNOSTIC_CATEGORIES,
  DIAGNOSTIC_CATEGORY_LABELS,
  DIAGNOSTIC_ORDER_STATUS_LABELS,
  DIAGNOSTIC_RESULT_DATA_TYPE_LABELS,
  EXAM_CASE_STATUS_LABELS,
  PATIENT_GENDER_LABELS,
  STATION_ORDER_SOURCE_LABELS,
  getAbnormalFlagBadgeVariant,
  getDiagnosticOrderStatusBadgeVariant,
  getExamCaseStatusBadgeVariant,
} from '../../shared/constants/domain'
import { cn } from '../../shared/utils/cn'
import { calculateAgeYears, formatDateTime } from '../../shared/utils/format'
import { useDebouncedValue } from '../../shared/utils/useDebouncedValue'
import { CancelDiagnosticOrderModal } from './components/CancelDiagnosticOrderModal'
import { DiagnosticOrderResultDrawer } from './components/DiagnosticOrderResultDrawer'
import { useDiagnosticOrdersQueueQuery } from './hooks'
import type { DiagnosticOrderQueueItemDto } from './types'

export function DiagnosticOrdersPage() {
  const [categoryTab, setCategoryTab] = useState('')
  const [statusFilter, setStatusFilter] = useState('')
  const [searchInput, setSearchInput] = useState('')
  const debouncedSearch = useDebouncedValue(searchInput, 300)

  const [selectedOrderId, setSelectedOrderId] = useState<string | null>(null)
  const [cancelTarget, setCancelTarget] = useState<DiagnosticOrderQueueItemDto | null>(null)

  const summaryQuery = useDiagnosticOrdersQueueQuery(
    debouncedSearch.trim() ? { search: debouncedSearch.trim() } : undefined,
  )

  const queueQuery = useDiagnosticOrdersQueueQuery({
    category: categoryTab || undefined,
    status: statusFilter || undefined,
    search: debouncedSearch.trim() || undefined,
  })

  const stats = useMemo(() => {
    const all = summaryQuery.data ?? []
    let ordered = 0
    let resulted = 0
    let abnormal = 0
    for (const item of all) {
      if (item.status === 'ORDERED') ordered += 1
      else if (item.status === 'RESULTED') resulted += 1
      if (item.status === 'RESULTED' && item.abnormalFlag !== 'NORMAL') abnormal += 1
    }
    return { total: all.length, ordered, resulted, abnormal }
  }, [summaryQuery.data])

  const rows = queueQuery.data ?? []

  return (
    <div className="space-y-4">
      {/* Header */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <p className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            QUẦY CẬN LÂM SÀNG · XÉT NGHIỆM &amp; CĐHA
          </p>
          <h1 className="mt-0.5 text-xl font-bold tracking-tight text-slate-900">
            Thực hiện &amp; Trả kết quả Cận lâm sàng
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            Hỗ trợ đầy đủ 4 kiểu kết quả (Số, Văn bản, Danh mục, Bảng đa thông số), tự động cảnh
            báo bất thường theo ngưỡng tham chiếu Nam/Nữ.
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

      {/* Unified Summary Strip */}
      <div className="grid grid-cols-1 divide-y divide-[#E2E8F0] rounded-md border border-[#E2E8F0] bg-white sm:grid-cols-2 sm:divide-y-0 lg:grid-cols-4 lg:divide-x">
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Tổng phiếu CLS trong ca</p>
          <p className="mt-1 font-mono text-lg font-semibold text-slate-900 tabular-nums">
            {stats.total}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Chờ thực hiện</p>
          <p className="mt-1 font-mono text-lg font-semibold text-amber-700 tabular-nums">
            {stats.ordered}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Đã có kết quả</p>
          <p className="mt-1 font-mono text-lg font-semibold text-emerald-700 tabular-nums">
            {stats.resulted}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Kết quả bất thường</p>
          <p className="mt-1 font-mono text-lg font-semibold text-red-700 tabular-nums">
            {stats.abnormal}
          </p>
        </div>
      </div>

      {/* Category Tabs & Filters */}
      <div className="space-y-2.5 rounded-md border border-[#E2E8F0] bg-white p-3">
        <div className="flex flex-wrap gap-1">
          {[
            { value: '', label: 'Tất cả' },
            ...DIAGNOSTIC_CATEGORIES.map((c) => ({
              value: c,
              label:
                c === 'IMAGING' ? 'CĐHA & TDCN' : DIAGNOSTIC_CATEGORY_LABELS[c],
            })),
          ].map((tab) => {
            const active = categoryTab === tab.value
            return (
              <button
                key={tab.value || 'ALL'}
                type="button"
                onClick={() => setCategoryTab(tab.value)}
                className={cn(
                  'rounded-md border px-3 py-1.5 text-xs font-medium transition-colors',
                  active
                    ? 'border-[#0F766E] bg-[#F0FDFA] font-semibold text-[#0F766E]'
                    : 'border-[#E2E8F0] bg-white text-slate-600 hover:text-slate-900',
                )}
              >
                {tab.label}
              </button>
            )
          })}
        </div>

        <div className="grid grid-cols-1 gap-2.5 md:grid-cols-12">
          <div className="md:col-span-4">
            <Select
              aria-label="Lọc theo trạng thái phiếu CLS"
              value={statusFilter}
              onChange={(e) => setStatusFilter(e.target.value)}
              options={[
                { value: '', label: 'Tất cả trạng thái phiếu' },
                { value: 'ORDERED', label: 'Chờ thực hiện' },
                { value: 'RESULTED', label: 'Đã có kết quả' },
                { value: 'CANCELLED', label: 'Đã hủy' },
              ]}
            />
          </div>
          <div className="md:col-span-8">
            <Input
              value={searchInput}
              onChange={(e) => setSearchInput(e.target.value)}
              placeholder="Tìm mã hồ sơ, CCCD, họ tên người khám..."
              aria-label="Tìm kiếm phiếu cận lâm sàng"
              leftElement={<Search className="h-3.5 w-3.5" />}
            />
          </div>
        </div>
      </div>

      {queueQuery.isError && (
        <Alert variant="error" title="Không tải được hàng đợi phiếu CLS">
          {extractApiErrorMessage(queueQuery.error)}
        </Alert>
      )}

      {/* High-density Table */}
      <Card>
        {queueQuery.isLoading ? (
          <PageLoader message="Đang tải hàng đợi phiếu cận lâm sàng..." />
        ) : (
          <>
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead className="w-11">STT</TableHead>
                  <TableHead>Mã hồ sơ</TableHead>
                  <TableHead>Người khám</TableHead>
                  <TableHead>Dịch vụ CLS</TableHead>
                  <TableHead className="hidden 2xl:table-cell">Nguồn chỉ định</TableHead>
                  <TableHead>Kết quả &amp; Tham chiếu</TableHead>
                  <TableHead>Cờ &amp; Trạng thái</TableHead>
                  <TableHead className="text-right">Thao tác</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {rows.length === 0 ? (
                  <EmptyTableState
                    colSpan={8}
                    title="Không có phiếu CLS phù hợp"
                    description="Thử thay đổi nhóm dịch vụ, trạng thái hoặc từ khóa tìm kiếm."
                  />
                ) : (
                  rows.map((item, idx) => {
                    const age = calculateAgeYears(item.dateOfBirth)
                    const isAbnormal =
                      item.status === 'RESULTED' && item.abnormalFlag !== 'NORMAL'
                    const displayValue =
                      item.resultNumeric !== null && item.resultNumeric !== undefined
                        ? `${item.resultNumeric}${item.unitSnapshot ? ` ${item.unitSnapshot}` : ''}`
                        : item.resultText ?? (item.status === 'RESULTED' ? 'Đã có bảng thông số' : '—')

                    return (
                      <TableRow key={item.orderId}>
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
                            {item.serviceCode}{' '}
                            <span className="text-slate-400">
                              · {DIAGNOSTIC_RESULT_DATA_TYPE_LABELS[item.resultDataType] ?? 'Khác'}
                            </span>
                            {item.orderSource === 'DOCTOR_SUPPLEMENTAL' && (
                              <span className="ml-1 font-sans text-[11px] font-medium text-[#0F766E] 2xl:hidden">
                                · Bổ sung
                              </span>
                            )}
                          </p>
                          <p className="max-w-[155px] truncate text-[13px] text-slate-700">
                            {item.serviceNameSnapshot}
                          </p>
                        </TableCell>
                        <TableCell className="hidden text-xs text-slate-600 2xl:table-cell">
                          {item.orderSource === 'DOCTOR_SUPPLEMENTAL' ? (
                            <span className="inline-block rounded-sm border border-[#E2E8F0] bg-[#FAFBFC] px-1.5 py-0.5 text-[11px] font-medium text-slate-700">
                              Chỉ định bổ sung
                            </span>
                          ) : (
                            <span>{STATION_ORDER_SOURCE_LABELS[item.orderSource]}</span>
                          )}
                        </TableCell>
                        <TableCell>
                          <p
                            className={cn(
                              'max-w-[180px] truncate font-mono text-[12px] tabular-nums',
                              isAbnormal
                                ? 'font-semibold text-red-700'
                                : 'font-medium text-slate-800',
                            )}
                          >
                            {displayValue}
                          </p>
                          <p className="max-w-[180px] truncate font-mono text-[11px] text-slate-400 tabular-nums">
                            TC: {item.refRangeSnapshot ?? '—'}
                          </p>
                        </TableCell>
                        <TableCell>
                          <div className="flex flex-col items-start gap-1">
                            <Badge variant={getDiagnosticOrderStatusBadgeVariant(item.status)} withDot>
                              {DIAGNOSTIC_ORDER_STATUS_LABELS[item.status]}
                            </Badge>
                            {isAbnormal && (
                              <Badge variant={getAbnormalFlagBadgeVariant(item.abnormalFlag)} withDot>
                                {CLINICAL_ABNORMAL_FLAG_LABELS[item.abnormalFlag]}
                              </Badge>
                            )}
                            {item.resultedAt && (
                              <span className="font-mono text-[10.5px] text-slate-400 tabular-nums">
                                {formatDateTime(item.resultedAt)}
                              </span>
                            )}
                          </div>
                        </TableCell>
                        <TableCell className="text-right whitespace-nowrap">
                          <div className="flex items-center justify-end gap-1.5">
                            <Button
                              variant={item.status === 'ORDERED' ? 'primary' : 'outline'}
                              size="xs"
                              className="whitespace-nowrap"
                              leftIcon={<FlaskConical className="h-3 w-3 shrink-0" />}
                              onClick={() => setSelectedOrderId(item.orderId)}
                            >
                              {item.status === 'ORDERED' ? 'Nhập kết quả' : 'Xem kết quả'}
                            </Button>
                            {item.status === 'ORDERED' && (
                              <button
                                type="button"
                                title="Hủy phiếu CLS"
                                aria-label="Hủy phiếu CLS"
                                onClick={() => setCancelTarget(item)}
                                className="rounded-md border border-[#E2E8F0] bg-white p-1.5 text-slate-400 transition-colors hover:border-red-300 hover:bg-red-50 hover:text-red-600"
                              >
                                <Ban className="h-3.5 w-3.5" />
                              </button>
                            )}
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
                Hiển thị <strong className="text-slate-700">{rows.length}</strong> / {stats.total}{' '}
                phiếu CLS
              </span>
              <span className="text-[11px] text-slate-400">
                Theo thứ tự chỉ định
              </span>
            </div>
          </>
        )}
      </Card>

      <DiagnosticOrderResultDrawer
        orderId={selectedOrderId}
        onClose={() => setSelectedOrderId(null)}
      />

      {cancelTarget && (
        <CancelDiagnosticOrderModal
          isOpen
          onClose={() => setCancelTarget(null)}
          orderId={cancelTarget.orderId}
          caseCode={cancelTarget.caseCode}
          serviceName={cancelTarget.serviceNameSnapshot}
          rowVersion={cancelTarget.rowVersion}
          onCancelled={() => {
            void queueQuery.refetch()
            void summaryQuery.refetch()
          }}
        />
      )}
    </div>
  )
}

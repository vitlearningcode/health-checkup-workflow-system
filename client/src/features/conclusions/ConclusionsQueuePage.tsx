import { ArrowRight, Search } from 'lucide-react'
import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { extractApiErrorMessage } from '../../shared/api/problemDetails'
import { ClinicalMetricValue } from '../../shared/components/clinical'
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
  EXAM_PURPOSE_LABELS,
  EXAM_PURPOSE_TYPES,
  HEALTH_CLASSIFICATION_LABELS,
  PATIENT_GENDER_LABELS,
  formatConclusionVersionLabel,
  getExamCaseStatusBadgeVariant,
  getExamCaseStatusLabel,
  getExamModeLabel,
  getExamPurposeLabel,
  getHealthClassificationBadgeVariant,
  type HealthClassification,
} from '../../shared/constants/domain'
import { cn } from '../../shared/utils/cn'
import { calculateAgeYears, formatDateTime } from '../../shared/utils/format'
import { useDebouncedValue } from '../../shared/utils/useDebouncedValue'
import { useConclusionsQueueQuery } from './hooks'

type QueueTab = 'READY_FOR_CONCLUSION' | 'AMENDED' | 'CONCLUDED_LOCKED' | 'ALL'

const QUEUE_TABS: readonly { key: QueueTab; label: string }[] = [
  { key: 'READY_FOR_CONCLUSION', label: 'Chờ kết luận' },
  { key: 'AMENDED', label: 'Đang đính chính' },
  { key: 'CONCLUDED_LOCKED', label: 'Đã khóa sổ' },
  { key: 'ALL', label: 'Tất cả' },
]

export function ConclusionsQueuePage() {
  const [activeTab, setActiveTab] = useState<QueueTab>('READY_FOR_CONCLUSION')
  const [purposeType, setPurposeType] = useState('')
  const [search, setSearch] = useState('')
  const debouncedSearch = useDebouncedValue(search, 250)

  const summaryQuery = useConclusionsQueueQuery({ status: 'ALL' })
  const queueQuery = useConclusionsQueueQuery({
    status: activeTab,
    purposeType: purposeType || undefined,
    search: debouncedSearch.trim() || undefined,
  })

  const counts = useMemo(() => {
    const all = summaryQuery.data ?? []
    let ready = 0
    let amended = 0
    let locked = 0
    for (const item of all) {
      if (item.status === 'READY_FOR_CONCLUSION') ready += 1
      else if (item.status === 'AMENDED') amended += 1
      else if (item.status === 'CONCLUDED_LOCKED') locked += 1
    }
    return { ready, amended, locked, total: all.length }
  }, [summaryQuery.data])

  const items = queueQuery.data ?? []

  return (
    <div className="space-y-4">
      {/* Page Header */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <span className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            VẬN HÀNH KSK · KẾT LUẬN
          </span>
          <h1 className="mt-1 text-xl font-bold tracking-tight text-slate-900">
            Hàng đợi Bác sĩ Kết luận
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            Rà soát tổng hợp kết quả thể lực, chuyên khoa và cận lâm sàng để ký kết luận, mở đính
            chính hoặc xuất Giấy khám sức khỏe.
          </p>
        </div>
      </div>

      {/* Unified 3-cell flat Summary Strip */}
      <div className="grid grid-cols-1 divide-y divide-slate-200 rounded-md border border-[#E2E8F0] bg-white sm:grid-cols-3 sm:divide-x sm:divide-y-0">
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Hồ sơ chờ kết luận</p>
          <p className="mt-1 text-[16px]">
            <ClinicalMetricValue
              value={counts.ready}
              unit="hồ sơ"
              valueClassName={counts.ready > 0 ? 'text-[#0F766E]' : 'text-slate-900'}
            />
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Hồ sơ đang đính chính</p>
          <p className="mt-1 text-[16px]">
            <ClinicalMetricValue
              value={counts.amended}
              unit="hồ sơ"
              valueClassName={counts.amended > 0 ? 'text-[#B45309]' : 'text-slate-900'}
            />
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Hồ sơ đã khóa sổ</p>
          <p className="mt-1 text-[16px]">
            <ClinicalMetricValue value={counts.locked} unit="hồ sơ" valueClassName="text-slate-900" />
          </p>
        </div>
      </div>

      {/* Status Tabs */}
      <div className="flex flex-wrap items-center gap-1 border-b border-[#E2E8F0]">
        {QUEUE_TABS.map((tab) => {
          const isActive = activeTab === tab.key
          const tabCount =
            tab.key === 'READY_FOR_CONCLUSION'
              ? counts.ready
              : tab.key === 'AMENDED'
                ? counts.amended
                : tab.key === 'CONCLUDED_LOCKED'
                  ? counts.locked
                  : counts.total
          return (
            <button
              key={tab.key}
              type="button"
              onClick={() => setActiveTab(tab.key)}
              className={cn(
                'relative -mb-px border-b-2 px-4 py-2 text-[13px] font-medium transition-colors',
                isActive
                  ? 'border-[#0F766E] font-semibold text-[#0F766E]'
                  : 'border-transparent text-slate-600 hover:text-slate-900',
              )}
            >
              {tab.label}
              <span className="ml-1.5 font-mono text-[11.5px] text-slate-400 tabular-nums">
                {tabCount}
              </span>
            </button>
          )
        })}
      </div>

      {/* Search & Filter Toolbar */}
      <div className="grid grid-cols-1 gap-2.5 rounded-md border border-[#E2E8F0] bg-white p-3 sm:grid-cols-3">
        <div className="sm:col-span-2">
          <Input
            placeholder="Tìm theo mã hồ sơ, CCCD hoặc họ tên người khám..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            leftElement={<Search className="h-3.5 w-3.5" />}
          />
        </div>
        <Select
          aria-label="Lọc theo mục đích khám"
          value={purposeType}
          onChange={(e) => setPurposeType(e.target.value)}
          options={[
            { value: '', label: 'Tất cả mục đích khám' },
            ...EXAM_PURPOSE_TYPES.map((p) => ({
              value: p,
              label: EXAM_PURPOSE_LABELS[p],
            })),
          ]}
        />
      </div>

      {/* High-density Table */}
      {queueQuery.isLoading ? (
        <PageLoader message="Đang tải hàng đợi kết luận..." />
      ) : queueQuery.isError ? (
        <Alert
          variant="error"
          title="Không tải được hàng đợi kết luận"
          action={
            <Button variant="outline" size="xs" onClick={() => void queueQuery.refetch()}>
              Thử lại
            </Button>
          }
        >
          {extractApiErrorMessage(queueQuery.error)}
        </Alert>
      ) : (
        <Card>
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Mã hồ sơ</TableHead>
                <TableHead>Người khám</TableHead>
                <TableHead>Loại hình &amp; Gói khám</TableHead>
                <TableHead>Phân loại sức khỏe</TableHead>
                <TableHead className="text-center">Chỉ số bất thường</TableHead>
                <TableHead>Trạng thái</TableHead>
                <TableHead className="text-right">Thao tác</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {items.length === 0 ? (
                <EmptyTableState
                  colSpan={7}
                  title="Chưa có hồ sơ phù hợp"
                  description="Thử chuyển sang thẻ trạng thái khác hoặc xóa từ khóa tìm kiếm."
                />
              ) : (
                items.map((item) => {
                  const age = calculateAgeYears(item.dateOfBirth)
                  const displayedClass =
                    item.status === 'CONCLUDED_LOCKED'
                      ? item.currentFinalClassification
                      : item.suggestedClassification
                  const actionLabel =
                    item.status === 'AMENDED'
                      ? 'Tiếp tục đính chính'
                      : item.status === 'CONCLUDED_LOCKED'
                        ? 'Xem hồ sơ'
                        : 'Rà soát & Kết luận'

                  return (
                    <TableRow key={item.examCaseId}>
                      <TableCell className="whitespace-nowrap">
                        <Link
                          to={`/conclusions/${item.examCaseId}`}
                          className="block font-mono text-[12px] font-semibold text-[#0F766E] hover:underline"
                        >
                          {item.caseCode}
                        </Link>
                        <p className="font-mono text-[11px] text-slate-400 tabular-nums">
                          {item.concludedAt
                            ? formatDateTime(item.concludedAt)
                            : formatDateTime(item.registeredAt)}
                        </p>
                      </TableCell>

                      <TableCell>
                        <p className="font-medium text-slate-900">{item.patientFullName}</p>
                        <p className="font-mono text-[11.5px] text-slate-500 tabular-nums">
                          {PATIENT_GENDER_LABELS[item.gender]}
                          {age !== null ? ` · ${age}t` : ''}
                          <span className="mx-1.5 text-slate-300">·</span>
                          {item.citizenId}
                        </p>
                      </TableCell>

                      <TableCell className="max-w-[240px]">
                        <p className="truncate font-medium text-slate-800">
                          {item.servicePackageName ?? getExamPurposeLabel(item.purposeType)}
                        </p>
                        <p className="truncate text-[11.5px] text-slate-500">
                          {getExamModeLabel(item.examMode)}
                          {item.corporateContractCode ? (
                            <>
                              <span className="mx-1.5 text-slate-300">·</span>
                              <span className="font-mono">{item.corporateContractCode}</span>
                            </>
                          ) : null}
                        </p>
                      </TableCell>

                      <TableCell className="whitespace-nowrap">
                        {!item.isClassificationApplicable ? (
                          <span className="text-xs text-slate-500">Không áp dụng</span>
                        ) : displayedClass && displayedClass >= 1 && displayedClass <= 5 ? (
                          <div className="space-y-0.5">
                            <Badge variant={getHealthClassificationBadgeVariant(displayedClass)}>
                              {HEALTH_CLASSIFICATION_LABELS[displayedClass as HealthClassification]}
                            </Badge>
                            {item.currentVersionNo > 0 && (
                              <p className="text-[11px] text-slate-500">
                                {formatConclusionVersionLabel(item.currentVersionNo)}
                              </p>
                            )}
                          </div>
                        ) : (
                          <span className="text-xs text-slate-400">Chưa đủ dữ liệu</span>
                        )}
                      </TableCell>

                      <TableCell className="text-center whitespace-nowrap">
                        {item.abnormalHighlightCount > 0 ? (
                          <span className="inline-flex items-center rounded-sm border border-[#FECDD3] bg-[#FFF1F2] px-2 py-0.5 text-[11.5px] font-medium text-[#BE123C]">
                            <span className="font-mono tabular-nums">
                              ! {item.abnormalHighlightCount}
                            </span>
                            <span className="ml-1">chỉ số</span>
                          </span>
                        ) : (
                          <span className="text-xs text-slate-400">0</span>
                        )}
                      </TableCell>

                      <TableCell className="whitespace-nowrap">
                        <Badge variant={getExamCaseStatusBadgeVariant(item.status)} withDot>
                          {getExamCaseStatusLabel(item.status)}
                        </Badge>
                      </TableCell>

                      <TableCell className="text-right whitespace-nowrap">
                        <Link
                          to={`/conclusions/${item.examCaseId}`}
                          className={cn(
                            'inline-flex items-center gap-1 rounded-md border px-2.5 py-1 text-xs font-medium transition-colors',
                            item.status === 'READY_FOR_CONCLUSION'
                              ? 'border-[#0F766E] bg-[#F0FDFA] text-[#0F766E] hover:bg-teal-100/70'
                              : item.status === 'AMENDED'
                                ? 'border-[#FDE68A] bg-[#FFFBEB] text-[#B45309] hover:bg-amber-100/70'
                                : 'border-[#E2E8F0] bg-white text-slate-700 hover:border-[#0F766E] hover:text-[#0F766E]',
                          )}
                        >
                          {actionLabel}
                          <ArrowRight className="h-3 w-3" />
                        </Link>
                      </TableCell>
                    </TableRow>
                  )
                })
              )}
            </TableBody>
          </Table>
          <CardFooter>
            <span className="tabular-nums">Hiển thị {items.length} hồ sơ</span>
            <span className="text-[11px] text-slate-400">
              Cập nhật trực tiếp theo trạng thái hoàn tất các trạm khám
            </span>
          </CardFooter>
        </Card>
      )}
    </div>
  )
}

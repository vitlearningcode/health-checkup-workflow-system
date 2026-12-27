import { ArrowRight, FileSpreadsheet } from 'lucide-react'
import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { useAuth } from '../../app/useAuth'
import { extractApiErrorMessage } from '../../shared/api/problemDetails'
import { ClinicalMetricValue } from '../../shared/components/clinical'
import {
  Alert,
  Badge,
  Button,
  Card,
  CardDescription,
  CardFooter,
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
  useToast,
} from '../../shared/components/ui'
import {
  CORPORATE_CONTRACT_STATUS_LABELS,
  getCorporateContractStatusBadgeVariant,
  getDiagnosticCategoryLabel,
  type CorporateContractStatus,
} from '../../shared/constants/domain'
import { cn } from '../../shared/utils/cn'
import { formatDate, getTodayIsoDate } from '../../shared/utils/format'
import { downloadCorporateSummaryReportApi } from '../corporate/api'
import { useCorporateContractsQuery } from '../corporate/hooks'
import { ClassificationDistributionCard } from './components/ClassificationDistributionCard'
import { DailyTrendChart } from './components/DailyTrendChart'
import { useManagementDashboardOverviewQuery } from './hooks'

type RangePreset = '7d' | '30d' | 'this_month' | 'all'

const vndFormatter = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 })

function formatIsoDate(date: Date): string {
  const yyyy = date.getFullYear()
  const mm = String(date.getMonth() + 1).padStart(2, '0')
  const dd = String(date.getDate()).padStart(2, '0')
  return `${yyyy}-${mm}-${dd}`
}

function getPresetDates(preset: RangePreset): { fromDate: string; toDate: string } {
  const today = new Date()
  const toDate = formatIsoDate(today)
  if (preset === '7d') {
    const from = new Date(today)
    from.setDate(today.getDate() - 6)
    return { fromDate: formatIsoDate(from), toDate }
  }
  if (preset === 'this_month') {
    const from = new Date(today.getFullYear(), today.getMonth(), 1)
    return { fromDate: formatIsoDate(from), toDate }
  }
  if (preset === 'all') {
    const from = new Date(today)
    from.setDate(today.getDate() - 365)
    return { fromDate: formatIsoDate(from), toDate }
  }
  const from = new Date(today)
  from.setDate(today.getDate() - 29)
  return { fromDate: formatIsoDate(from), toDate }
}

const PRESET_OPTIONS: readonly { key: RangePreset; label: string }[] = [
  { key: '7d', label: '7 ngày qua' },
  { key: '30d', label: '30 ngày qua' },
  { key: 'this_month', label: 'Tháng này' },
  { key: 'all', label: 'Tất cả (1 năm)' },
]

export function DashboardPage() {
  const { hasAnyRole } = useAuth()
  const toast = useToast()
  const canManageContracts = hasAnyRole(['RECEPTIONIST', 'ADMIN'])

  const initialDates = useMemo(() => getPresetDates('this_month'), [])
  const [activePreset, setActivePreset] = useState<RangePreset | 'custom'>('this_month')
  const [fromDate, setFromDate] = useState(initialDates.fromDate)
  const [toDate, setToDate] = useState(initialDates.toDate)
  const [contractId, setContractId] = useState('')
  const [exportingContractId, setExportingContractId] = useState<string | null>(null)

  const overviewQuery = useManagementDashboardOverviewQuery({
    fromDate,
    toDate,
    contractId: contractId || undefined,
  })

  // Only call /api/v1/corporate-contracts for authorized roles to prevent 403;
  // for other dashboard roles, keep an unfiltered overview query so the contract dropdown stays complete.
  const contractsQuery = useCorporateContractsQuery(undefined, canManageContracts)
  const unfilteredOverviewQuery = useManagementDashboardOverviewQuery(
    { fromDate, toDate },
    !canManageContracts,
  )

  const contractOptions = useMemo(() => {
    if (canManageContracts && contractsQuery.data) {
      return contractsQuery.data.map((c) => ({
        value: c.id,
        label: `${c.contractCode} — ${c.companyName}`,
      }))
    }
    const sourceList =
      unfilteredOverviewQuery.data?.corporateContractsProgress ??
      overviewQuery.data?.corporateContractsProgress ??
      []
    return sourceList.map((c) => ({
      value: c.contractId,
      label: `${c.contractCode} — ${c.companyName}`,
    }))
  }, [
    canManageContracts,
    contractsQuery.data,
    unfilteredOverviewQuery.data?.corporateContractsProgress,
    overviewQuery.data?.corporateContractsProgress,
  ])

  const applyPreset = (preset: RangePreset) => {
    const next = getPresetDates(preset)
    setActivePreset(preset)
    setFromDate(next.fromDate)
    setToDate(next.toDate)
  }

  const handleExportContractExcel = async (targetContractId: string, contractCode: string) => {
    setExportingContractId(targetContractId)
    try {
      await downloadCorporateSummaryReportApi(targetContractId, contractCode)
      toast.success(`Đã xuất báo cáo tổng hợp Excel cho hợp đồng ${contractCode}.`)
    } catch (err: unknown) {
      toast.error(extractApiErrorMessage(err, 'Không thể xuất báo cáo Excel hợp đồng.'))
    } finally {
      setExportingContractId(null)
    }
  }

  const data = overviewQuery.data
  const kpis = data?.kpis
  const maxStationWaiting = useMemo(
    () =>
      (data?.stationBottlenecks ?? []).reduce((max, s) => Math.max(max, s.waitingTotal), 1),
    [data?.stationBottlenecks],
  )
  const supplementalTotal = kpis
    ? kpis.supplementalStationValue + kpis.supplementalDiagnosticValue
    : 0

  return (
    <div className="space-y-4">
      {/* Page Header */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <span className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            QUẢN TRỊ · VẬN HÀNH
          </span>
          <h1 className="mt-1 text-xl font-bold tracking-tight text-slate-900">
            Tổng quan vận hành Khám sức khỏe
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            Theo dõi lưu lượng hồ sơ, tiến độ hoàn tất kết luận, cơ cấu sức khỏe và điểm nghẽn các
            trạm khám.
          </p>
        </div>

        {/* Quick Date Presets */}
        <div className="inline-flex flex-wrap rounded-md border border-[#E2E8F0] bg-white p-0.5">
          {PRESET_OPTIONS.map((opt) => (
            <button
              key={opt.key}
              type="button"
              onClick={() => applyPreset(opt.key)}
              className={cn(
                'rounded-sm px-2.5 py-1.5 text-xs font-medium transition-colors',
                activePreset === opt.key
                  ? 'bg-[#F0FDFA] font-semibold text-[#0F766E]'
                  : 'text-slate-600 hover:text-slate-900',
              )}
            >
              {opt.label}
            </button>
          ))}
        </div>
      </div>

      {/* Date Range & Contract Filter Toolbar */}
      <div className="grid grid-cols-1 gap-2.5 rounded-md border border-[#E2E8F0] bg-white p-3 sm:grid-cols-3 lg:grid-cols-4">
        <Input
          id="dashboard-from-date"
          type="date"
          label="Từ ngày"
          value={fromDate}
          max={toDate || getTodayIsoDate()}
          className="font-mono tabular-nums"
          onChange={(e) => {
            setActivePreset('custom')
            setFromDate(e.target.value)
          }}
        />
        <Input
          id="dashboard-to-date"
          type="date"
          label="Đến ngày"
          value={toDate}
          min={fromDate}
          className="font-mono tabular-nums"
          onChange={(e) => {
            setActivePreset('custom')
            setToDate(e.target.value)
          }}
        />
        <div className="sm:col-span-1 lg:col-span-2">
          <Select
            id="dashboard-contract"
            label="Lọc theo hợp đồng khám đoàn"
            value={contractId}
            onChange={(e) => setContractId(e.target.value)}
            options={[
              { value: '', label: 'Tất cả hồ sơ (Cá nhân & Khám đoàn)' },
              ...contractOptions,
            ]}
          />
        </div>
      </div>

      {overviewQuery.isLoading ? (
        <PageLoader message="Đang tổng hợp số liệu vận hành..." />
      ) : overviewQuery.isError || !data || !kpis ? (
        <Alert
          variant="error"
          title="Không tải được dữ liệu tổng quan vận hành"
          action={
            <Button variant="outline" size="xs" onClick={() => void overviewQuery.refetch()}>
              Thử lại
            </Button>
          }
        >
          {extractApiErrorMessage(overviewQuery.error)}
        </Alert>
      ) : (
        <>
          {/* 1. Unified Flat KPI Strip */}
          <div className="grid grid-cols-1 divide-y divide-slate-200 rounded-md border border-[#E2E8F0] bg-white sm:grid-cols-2 sm:divide-y-0 lg:grid-cols-4 lg:divide-x">
            <div className="px-4 py-3.5">
              <p className="text-xs text-slate-500">Tổng hồ sơ tiếp nhận</p>
              <div className="mt-1.5 text-[20px]">
                <ClinicalMetricValue
                  value={kpis.totalCases}
                  unit="hồ sơ"
                  valueClassName="text-slate-900"
                />
              </div>
              <p className="mt-1 text-[11.5px] text-slate-500">
                Cá nhân{' '}
                <span className="font-mono font-medium text-slate-700 tabular-nums">
                  {kpis.individualCaseCount}
                </span>{' '}
                · Khám đoàn{' '}
                <span className="font-mono font-medium text-slate-700 tabular-nums">
                  {kpis.corporateCaseCount}
                </span>
              </p>
            </div>

            <div className="px-4 py-3.5">
              <p className="text-xs text-slate-500">Tỷ lệ hoàn thành kết luận</p>
              <div className="mt-1.5 text-[20px]">
                <ClinicalMetricValue
                  value={kpis.completionRatePercent.toFixed(1)}
                  unit="%"
                  valueClassName="text-[#0F766E]"
                />
              </div>
              <p className="mt-1 text-[11.5px] text-slate-500">
                Đã khóa sổ{' '}
                <span className="font-mono font-medium text-slate-700 tabular-nums">
                  {kpis.concludedLockedCount}
                </span>{' '}
                · Chờ kết luận{' '}
                <span className="font-mono font-medium text-slate-700 tabular-nums">
                  {kpis.readyForConclusionCount}
                </span>
              </p>
            </div>

            <div className="px-4 py-3.5">
              <p className="text-xs text-slate-500">Doanh thu đầu vào đã thu</p>
              <div className="mt-1.5 text-[18px]">
                <ClinicalMetricValue
                  value={vndFormatter.format(kpis.gatekeepingPaidRevenue)}
                  unit="đ"
                  valueClassName="text-slate-900"
                />
              </div>
              <p className="mt-1 text-[11.5px] text-slate-500">
                Chỉ định bổ sung:{' '}
                <ClinicalMetricValue
                  value={vndFormatter.format(supplementalTotal)}
                  unit="đ"
                  valueClassName="text-[11.5px] font-medium text-slate-700"
                  unitClassName="ml-0.5 text-[10.5px]"
                />
              </p>
            </div>

            <div className="px-4 py-3.5">
              <p className="text-xs text-slate-500">Tổng công nợ khám đoàn</p>
              <div className="mt-1.5 text-[18px]">
                <ClinicalMetricValue
                  value={vndFormatter.format(kpis.corporateDebtTotal)}
                  unit="đ"
                  valueClassName="text-slate-900"
                />
              </div>
              <p className="mt-1 text-[11.5px] text-slate-500">
                Đang khám{' '}
                <span className="font-mono font-medium text-slate-700 tabular-nums">
                  {kpis.inProgressCount}
                </span>
                {kpis.amendedCount > 0 ? (
                  <>
                    {' '}
                    · Đính chính{' '}
                    <span className="font-mono font-medium text-[#B45309] tabular-nums">
                      {kpis.amendedCount}
                    </span>
                  </>
                ) : null}
              </p>
            </div>
          </div>

          {/* 2 & 3. Daily Trend Chart + Health Classification Distribution */}
          <div className="grid grid-cols-1 gap-4 lg:grid-cols-12">
            <div className="lg:col-span-7">
              <DailyTrendChart points={data.dailyTimeSeries} />
            </div>
            <div className="lg:col-span-5">
              <ClassificationDistributionCard items={data.classificationDistribution} />
            </div>
          </div>

          {/* 4. Parallel Operational Bottleneck Monitors */}
          <div className="grid grid-cols-1 gap-4 lg:grid-cols-2">
            {/* Specialty Station Backlog */}
            <Card>
              <CardHeader>
                <div>
                  <CardTitle>Trạm chuyên khoa đang tồn đọng</CardTitle>
                  <CardDescription>
                    Số lượt hồ sơ đang chờ và đang khám tại từng bàn chuyên khoa
                  </CardDescription>
                </div>
              </CardHeader>
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>Chuyên khoa</TableHead>
                    <TableHead className="text-right">Chờ khám</TableHead>
                    <TableHead className="text-right">Đang khám</TableHead>
                    <TableHead className="w-36 text-right">Tổng tồn</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {data.stationBottlenecks.length === 0 ? (
                    <EmptyTableState
                      colSpan={4}
                      title="Không có trạm khám tồn đọng"
                      description="Tất cả bàn chuyên khoa hiện đã xử lý xong."
                    />
                  ) : (
                    data.stationBottlenecks.map((st) => {
                      const isSevere = st.waitingTotal >= 10
                      const isModerate = st.waitingTotal >= 5 && st.waitingTotal < 10
                      const barPct = Math.round((st.waitingTotal / maxStationWaiting) * 100)
                      return (
                        <TableRow key={st.specialtyId}>
                          <TableCell className="font-medium text-slate-800">
                            {st.specialtyName}
                          </TableCell>
                          <TableCell className="text-right font-mono text-xs text-slate-600 tabular-nums">
                            {st.pendingCount}
                          </TableCell>
                          <TableCell className="text-right font-mono text-xs text-slate-600 tabular-nums">
                            {st.inProgressCount}
                          </TableCell>
                          <TableCell>
                            <div className="flex items-center justify-end gap-2">
                              <div className="h-1.5 w-16 overflow-hidden rounded-sm bg-slate-100">
                                <div
                                  className={cn(
                                    'h-full rounded-sm',
                                    isSevere
                                      ? 'bg-[#BE123C]'
                                      : isModerate
                                        ? 'bg-[#D97706]'
                                        : 'bg-[#0F766E]',
                                  )}
                                  style={{ width: `${barPct}%` }}
                                />
                              </div>
                              <span
                                className={cn(
                                  'w-7 text-right font-mono text-xs font-semibold tabular-nums',
                                  isSevere
                                    ? 'text-[#BE123C]'
                                    : isModerate
                                      ? 'text-[#B45309]'
                                      : 'text-slate-900',
                                )}
                              >
                                {st.waitingTotal}
                              </span>
                            </div>
                          </TableCell>
                        </TableRow>
                      )
                    })
                  )}
                </TableBody>
              </Table>
            </Card>

            {/* Diagnostic Categories Backlog */}
            <Card>
              <CardHeader>
                <div>
                  <CardTitle>Nhóm Cận lâm sàng &amp; Phiếu bất thường</CardTitle>
                  <CardDescription>
                    Theo dõi tồn đọng chờ trả kết quả và tỷ lệ bất thường theo nhóm kỹ thuật
                  </CardDescription>
                </div>
              </CardHeader>
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>Nhóm cận lâm sàng</TableHead>
                    <TableHead className="text-right">Chờ kết quả</TableHead>
                    <TableHead className="text-right">Đã trả</TableHead>
                    <TableHead className="text-right">Bất thường</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {data.diagnosticBottlenecks.length === 0 ? (
                    <EmptyTableState
                      colSpan={4}
                      title="Chưa có phiếu cận lâm sàng"
                      description="Không có chỉ định CLS trong khoảng thời gian đã chọn."
                    />
                  ) : (
                    data.diagnosticBottlenecks.map((diag) => {
                      const highPending = diag.pendingCount >= 10
                      return (
                        <TableRow key={diag.category}>
                          <TableCell className="font-medium text-slate-800">
                            {getDiagnosticCategoryLabel(diag.category)}
                          </TableCell>
                          <TableCell
                            className={cn(
                              'text-right font-mono text-xs font-semibold tabular-nums',
                              highPending
                                ? 'text-[#B45309]'
                                : diag.pendingCount > 0
                                  ? 'text-slate-900'
                                  : 'text-slate-400',
                            )}
                          >
                            {diag.pendingCount}
                          </TableCell>
                          <TableCell className="text-right font-mono text-xs text-slate-700 tabular-nums">
                            {diag.resultedCount}
                          </TableCell>
                          <TableCell className="text-right whitespace-nowrap">
                            {diag.abnormalCount > 0 ? (
                              <span className="inline-flex items-center rounded-sm border border-[#FECDD3] bg-[#FFF1F2] px-1.5 py-0.5 font-mono text-[11px] font-medium text-[#BE123C] tabular-nums">
                                ! {diag.abnormalCount}
                              </span>
                            ) : (
                              <span className="font-mono text-xs text-slate-400 tabular-nums">
                                0
                              </span>
                            )}
                          </TableCell>
                        </TableRow>
                      )
                    })
                  )}
                </TableBody>
              </Table>
            </Card>
          </div>

          {/* 5. Corporate Contracts Progress Table */}
          <Card>
            <CardHeader>
              <div>
                <CardTitle>Tiến độ Hợp đồng Khám đoàn</CardTitle>
                <CardDescription>
                  Theo dõi tỷ lệ tiếp đón, hoàn tất kết luận và xuất báo cáo tổng hợp theo từng
                  doanh nghiệp
                </CardDescription>
              </div>
            </CardHeader>
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>Hợp đồng / Doanh nghiệp</TableHead>
                  <TableHead>Trạng thái</TableHead>
                  <TableHead className="text-right">Đã tiếp nhận</TableHead>
                  <TableHead className="text-right">Đã vào khám</TableHead>
                  <TableHead className="text-right">Đã kết luận</TableHead>
                  <TableHead className="w-44">Tiến độ hoàn thành</TableHead>
                  <TableHead className="text-right">Thao tác</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {data.corporateContractsProgress.length === 0 ? (
                  <EmptyTableState
                    colSpan={7}
                    title="Chưa có hợp đồng khám đoàn"
                    description="Chưa ghi nhận hợp đồng khám sức khỏe doanh nghiệp phù hợp bộ lọc."
                  />
                ) : (
                  data.corporateContractsProgress.map((c) => {
                    const statusLabel =
                      c.status in CORPORATE_CONTRACT_STATUS_LABELS
                        ? CORPORATE_CONTRACT_STATUS_LABELS[c.status as CorporateContractStatus]
                        : c.status
                    const clampedPct = Math.min(100, Math.max(0, c.progressPercent))

                    return (
                      <TableRow key={c.contractId}>
                        <TableCell>
                          <p className="font-mono text-[12px] font-semibold text-slate-900">
                            {c.contractCode}
                          </p>
                          <p className="truncate text-[13px] text-slate-700">{c.companyName}</p>
                        </TableCell>
                        <TableCell className="whitespace-nowrap">
                          <Badge variant={getCorporateContractStatusBadgeVariant(c.status)} withDot>
                            {statusLabel}
                          </Badge>
                        </TableCell>
                        <TableCell className="text-right font-mono text-xs text-slate-700 tabular-nums">
                          {c.registeredCount} / {c.expectedHeadcount}
                        </TableCell>
                        <TableCell className="text-right font-mono text-xs text-slate-700 tabular-nums">
                          {c.checkedInCount}
                        </TableCell>
                        <TableCell className="text-right font-mono text-xs font-semibold text-slate-900 tabular-nums">
                          {c.concludedCount}
                        </TableCell>
                        <TableCell>
                          <div className="flex items-center gap-2">
                            <div className="h-1.5 flex-1 overflow-hidden rounded-sm bg-slate-100">
                              <div
                                className="h-full rounded-sm bg-[#0F766E]"
                                style={{ width: `${clampedPct}%` }}
                              />
                            </div>
                            <ClinicalMetricValue
                              value={c.progressPercent.toFixed(0)}
                              unit="%"
                              className="w-11 justify-end"
                              valueClassName="text-xs text-slate-800"
                              unitClassName="ml-0.5 text-[10.5px]"
                            />
                          </div>
                        </TableCell>
                        <TableCell className="text-right whitespace-nowrap">
                          <div className="inline-flex items-center gap-1.5">
                            <Button
                              variant="outline"
                              size="xs"
                              isLoading={exportingContractId === c.contractId}
                              leftIcon={<FileSpreadsheet className="h-3 w-3" />}
                              onClick={() =>
                                void handleExportContractExcel(c.contractId, c.contractCode)
                              }
                            >
                              Báo cáo Excel
                            </Button>
                            {canManageContracts && (
                              <Link
                                to={`/corporate-contracts/${c.contractId}`}
                                className="inline-flex h-7 items-center gap-1 rounded-md border border-[#E2E8F0] bg-white px-2 text-xs font-medium text-slate-700 transition-colors hover:border-[#0F766E] hover:text-[#0F766E]"
                              >
                                Chi tiết
                                <ArrowRight className="h-3 w-3" />
                              </Link>
                            )}
                          </div>
                        </TableCell>
                      </TableRow>
                    )
                  })
                )}
              </TableBody>
            </Table>
            <CardFooter>
              <span className="tabular-nums">
                Hiển thị {data.corporateContractsProgress.length} hợp đồng khám đoàn
              </span>
              <span className="font-mono text-[11px] text-slate-400 tabular-nums">
                Kỳ báo cáo: {formatDate(data.fromDate)} → {formatDate(data.toDate)}
              </span>
            </CardFooter>
          </Card>
        </>
      )}
    </div>
  )
}

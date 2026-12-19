import { Printer, Search } from 'lucide-react'
import { useMemo, useState } from 'react'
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
  EXAM_PURPOSE_LABELS,
  PATIENT_GENDER_LABELS,
  PAYMENT_METHODS,
  PAYMENT_METHOD_LABELS,
  PAYMENT_STATUS_LABELS,
} from '../../shared/constants/domain'
import { cn } from '../../shared/utils/cn'
import { formatCurrencyVnd, formatDateTime } from '../../shared/utils/format'
import { useDebouncedValue } from '../../shared/utils/useDebouncedValue'
import { useExamCasesQuery } from '../reception/hooks'
import { ConfirmIntakePaymentDrawer } from './components/ConfirmIntakePaymentDrawer'
import { PaymentReceiptModal } from './components/PaymentReceiptModal'
import { useBillingPaymentsQuery, usePendingBillingCasesQuery } from './hooks'
import type { BillingPaymentDto, PendingBillingCaseDto } from './types'

type BillingTab = 'pending' | 'history'

export function BillingPage() {
  const [activeTab, setActiveTab] = useState<BillingTab>('pending')

  const [pendingSearch, setPendingSearch] = useState('')
  const debouncedPendingSearch = useDebouncedValue(pendingSearch, 250)

  const [historySearch, setHistorySearch] = useState('')
  const debouncedHistorySearch = useDebouncedValue(historySearch, 250)
  const [methodFilter, setMethodFilter] = useState('')

  const [selectedPendingCase, setSelectedPendingCase] = useState<PendingBillingCaseDto | null>(null)
  const [receiptState, setReceiptState] = useState<{ id: string; note?: string } | null>(null)

  const pendingQuery = usePendingBillingCasesQuery({
    search: debouncedPendingSearch.trim() || undefined,
  })
  const paymentsQuery = useBillingPaymentsQuery({
    paymentMethod: methodFilter || undefined,
    search: debouncedHistorySearch.trim() || undefined,
  })
  const examCasesQuery = useExamCasesQuery()

  const pendingCases = useMemo(() => pendingQuery.data ?? [], [pendingQuery.data])
  const payments = useMemo(() => paymentsQuery.data ?? [], [paymentsQuery.data])

  const examCaseMap = useMemo(() => {
    const map = new Map<string, { caseCode: string; patientFullName: string; citizenId: string }>()
    for (const c of examCasesQuery.data ?? []) {
      map.set(c.id, {
        caseCode: c.caseCode,
        patientFullName: c.patientFullName,
        citizenId: c.citizenId,
      })
    }
    return map
  }, [examCasesQuery.data])

  const summary = useMemo(() => {
    const pendingAmountTotal = pendingCases.reduce((sum, c) => sum + c.totalAmount, 0)
    const confirmedCount = payments.filter((p) => p.status === 'CONFIRMED').length
    return {
      pendingCount: pendingCases.length,
      pendingAmountTotal,
      confirmedCount,
    }
  }, [pendingCases, payments])

  const handlePaymentConfirmed = (payment: BillingPaymentDto, cashierNote: string) => {
    setSelectedPendingCase(null)
    setReceiptState({ id: payment.id, note: cashierNote })
  }

  return (
    <div className="space-y-4">
      {/* Page Header */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <span className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            VẬN HÀNH KSK · QUẦY THU NGÂN
          </span>
          <h1 className="mt-1 text-xl font-bold tracking-tight text-slate-900">
            Xác nhận thanh toán đầu vào
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            Xác nhận thu phí một lần cho hồ sơ cá nhân để mở khóa khám{' '}
            <span className="font-mono">REGISTERED → IN_PROGRESS</span> và in phiếu thu.
          </p>
        </div>
      </div>

      {/* Unified 3-cell Summary Strip */}
      <div className="grid grid-cols-1 divide-y divide-slate-200 rounded-md border border-[#E2E8F0] bg-white sm:grid-cols-3 sm:divide-x sm:divide-y-0">
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Hồ sơ chờ thu đầu vào</p>
          <p className="mt-1 font-mono text-[15px] font-semibold text-amber-700 tabular-nums">
            {summary.pendingCount} hồ sơ
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Tổng số tiền chờ thu</p>
          <p className="mt-1 font-mono text-[15px] font-semibold text-slate-900 tabular-nums">
            {formatCurrencyVnd(summary.pendingAmountTotal)}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Tổng biên lai đã xác nhận</p>
          <p className="mt-1 font-mono text-[15px] font-semibold text-emerald-700 tabular-nums">
            {summary.confirmedCount} biên lai
          </p>
        </div>
      </div>

      {/* Tabs */}
      <div className="flex items-center gap-1 border-b border-[#E2E8F0]">
        <button
          type="button"
          onClick={() => setActiveTab('pending')}
          className={cn(
            'relative -mb-px border-b-2 px-4 py-2 text-[13px] font-medium transition-colors',
            activeTab === 'pending'
              ? 'border-[#0F766E] font-semibold text-[#0F766E]'
              : 'border-transparent text-slate-600 hover:text-slate-900',
          )}
        >
          Chờ thanh toán đầu vào
          <span className="ml-1.5 font-mono text-[11.5px] text-slate-500 tabular-nums">
            ({pendingCases.length})
          </span>
        </button>
        <button
          type="button"
          onClick={() => setActiveTab('history')}
          className={cn(
            'relative -mb-px border-b-2 px-4 py-2 text-[13px] font-medium transition-colors',
            activeTab === 'history'
              ? 'border-[#0F766E] font-semibold text-[#0F766E]'
              : 'border-transparent text-slate-600 hover:text-slate-900',
          )}
        >
          Lịch sử biên lai
          <span className="ml-1.5 font-mono text-[11.5px] text-slate-500 tabular-nums">
            ({payments.length})
          </span>
        </button>
      </div>

      {activeTab === 'pending' ? (
        <>
          <div className="rounded-md border border-[#E2E8F0] bg-white p-3">
            <div className="max-w-md">
              <Input
                placeholder="Tìm mã hồ sơ, CCCD hoặc họ tên người khám..."
                value={pendingSearch}
                onChange={(e) => setPendingSearch(e.target.value)}
                leftElement={<Search className="h-3.5 w-3.5" />}
              />
            </div>
          </div>

          {pendingQuery.isLoading ? (
            <PageLoader message="Đang tải hàng đợi chờ thanh toán đầu vào..." />
          ) : pendingQuery.isError ? (
            <Alert
              variant="error"
              title="Không tải được hàng đợi thu phí"
              action={
                <Button variant="outline" size="xs" onClick={() => void pendingQuery.refetch()}>
                  Thử lại
                </Button>
              }
            >
              {extractApiErrorMessage(pendingQuery.error)}
            </Alert>
          ) : (
            <Card>
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>Mã hồ sơ</TableHead>
                    <TableHead>Bệnh nhân &amp; CCCD</TableHead>
                    <TableHead>Loại / Gói khám</TableHead>
                    <TableHead className="text-right">Số tiền phải thu</TableHead>
                    <TableHead>Thời gian tiếp nhận</TableHead>
                    <TableHead className="text-right">Thao tác</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {pendingCases.length === 0 ? (
                    <EmptyTableState
                      colSpan={6}
                      title="Không có hồ sơ chờ thanh toán đầu vào"
                      description="Tất cả hồ sơ cá nhân đã được thu phí hoặc chưa có hồ sơ mới tiếp nhận."
                    />
                  ) : (
                    pendingCases.map((item) => (
                      <TableRow key={item.examCaseId}>
                        <TableCell className="font-mono text-[12px] font-semibold whitespace-nowrap text-slate-900">
                          {item.caseCode}
                        </TableCell>
                        <TableCell>
                          <p className="font-medium text-slate-900">{item.patientFullName}</p>
                          <p className="font-mono text-[11.5px] text-slate-500 tabular-nums">
                            {item.citizenId}
                            <span className="mx-1.5 text-slate-300">·</span>
                            {PATIENT_GENDER_LABELS[item.gender]}
                          </p>
                        </TableCell>
                        <TableCell className="max-w-[260px]">
                          <p className="truncate font-medium text-slate-800">
                            {item.servicePackageName ?? 'Khám theo yêu cầu (ON_DEMAND)'}
                          </p>
                          <p className="truncate text-[11.5px] text-slate-500">
                            {EXAM_PURPOSE_LABELS[item.purposeType]}
                          </p>
                        </TableCell>
                        <TableCell className="text-right font-mono text-[13px] font-bold whitespace-nowrap text-[#0F766E] tabular-nums">
                          {formatCurrencyVnd(item.totalAmount)}
                        </TableCell>
                        <TableCell className="font-mono text-[11.5px] whitespace-nowrap text-slate-500 tabular-nums">
                          {formatDateTime(item.registeredAt)}
                        </TableCell>
                        <TableCell className="text-right whitespace-nowrap">
                          <Button
                            variant="primary"
                            size="xs"
                            onClick={() => setSelectedPendingCase(item)}
                          >
                            Thu phí
                          </Button>
                        </TableCell>
                      </TableRow>
                    ))
                  )}
                </TableBody>
              </Table>
              <CardFooter>
                <span className="tabular-nums">
                  Hiển thị {pendingCases.length} hồ sơ chờ xác nhận thanh toán đầu vào
                </span>
                <span className="font-mono text-[11px] text-slate-400">
                  /api/v1/billing/pending-cases
                </span>
              </CardFooter>
            </Card>
          )}
        </>
      ) : (
        <>
          <div className="grid grid-cols-1 gap-2.5 rounded-md border border-[#E2E8F0] bg-white p-3 sm:grid-cols-3">
            <div className="sm:col-span-2">
              <Input
                placeholder="Tìm theo mã biên lai (VD: PT-2026-...)..."
                value={historySearch}
                onChange={(e) => setHistorySearch(e.target.value)}
                leftElement={<Search className="h-3.5 w-3.5" />}
              />
            </div>
            <Select
              aria-label="Lọc phương thức thanh toán"
              value={methodFilter}
              onChange={(e) => setMethodFilter(e.target.value)}
              options={[
                { value: '', label: 'Tất cả phương thức' },
                ...PAYMENT_METHODS.map((m) => ({
                  value: m,
                  label: PAYMENT_METHOD_LABELS[m],
                })),
              ]}
            />
          </div>

          {paymentsQuery.isLoading ? (
            <PageLoader message="Đang tải lịch sử biên lai..." />
          ) : paymentsQuery.isError ? (
            <Alert
              variant="error"
              title="Không tải được lịch sử biên lai"
              action={
                <Button variant="outline" size="xs" onClick={() => void paymentsQuery.refetch()}>
                  Thử lại
                </Button>
              }
            >
              {extractApiErrorMessage(paymentsQuery.error)}
            </Alert>
          ) : (
            <Card>
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>Mã biên lai</TableHead>
                    <TableHead>Hồ sơ &amp; Người khám</TableHead>
                    <TableHead>Phương thức</TableHead>
                    <TableHead className="text-right">Số tiền</TableHead>
                    <TableHead>Thời gian xác nhận</TableHead>
                    <TableHead>Trạng thái</TableHead>
                    <TableHead className="text-right">Thao tác</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {payments.length === 0 ? (
                    <EmptyTableState
                      colSpan={7}
                      title="Chưa có biên lai nào phù hợp"
                      description="Thử thay đổi bộ lọc phương thức thanh toán hoặc mã biên lai."
                    />
                  ) : (
                    payments.map((p) => {
                      const caseInfo = examCaseMap.get(p.examCaseId)
                      return (
                        <TableRow key={p.id}>
                          <TableCell className="font-mono text-[12px] font-semibold whitespace-nowrap text-slate-900 tabular-nums">
                            {p.receiptCode}
                          </TableCell>
                          <TableCell>
                            <p className="font-medium text-slate-900">
                              {caseInfo?.patientFullName ?? '—'}
                            </p>
                            <p className="font-mono text-[11px] text-slate-500 tabular-nums">
                              {caseInfo?.caseCode ?? p.examCaseId.slice(0, 8)}
                              {caseInfo ? ` · ${caseInfo.citizenId}` : ''}
                            </p>
                          </TableCell>
                          <TableCell className="text-xs text-slate-700">
                            {PAYMENT_METHOD_LABELS[p.paymentMethod]}
                          </TableCell>
                          <TableCell className="text-right font-mono text-[12.5px] font-semibold whitespace-nowrap text-slate-900 tabular-nums">
                            {formatCurrencyVnd(p.amount)}
                          </TableCell>
                          <TableCell className="font-mono text-[11.5px] whitespace-nowrap text-slate-500 tabular-nums">
                            {formatDateTime(p.confirmedAt)}
                          </TableCell>
                          <TableCell>
                            <Badge variant={p.status === 'CONFIRMED' ? 'active' : 'danger'} withDot>
                              {PAYMENT_STATUS_LABELS[p.status]}
                            </Badge>
                          </TableCell>
                          <TableCell className="text-right whitespace-nowrap">
                            <Button
                              variant="outline"
                              size="xs"
                              leftIcon={<Printer className="h-3 w-3" />}
                              onClick={() => setReceiptState({ id: p.id })}
                            >
                              Xem &amp; In
                            </Button>
                          </TableCell>
                        </TableRow>
                      )
                    })
                  )}
                </TableBody>
              </Table>
              <CardFooter>
                <span className="tabular-nums">Hiển thị {payments.length} biên lai</span>
                <span className="font-mono text-[11px] text-slate-400">
                  /api/v1/billing/payments
                </span>
              </CardFooter>
            </Card>
          )}
        </>
      )}

      <ConfirmIntakePaymentDrawer
        pendingCase={selectedPendingCase}
        onClose={() => setSelectedPendingCase(null)}
        onPaymentConfirmed={handlePaymentConfirmed}
      />

      <PaymentReceiptModal
        paymentId={receiptState?.id ?? null}
        cashierNote={receiptState?.note}
        onClose={() => setReceiptState(null)}
      />
    </div>
  )
}

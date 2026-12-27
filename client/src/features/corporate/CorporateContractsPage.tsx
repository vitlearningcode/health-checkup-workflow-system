import { ArrowRight, Edit2, Plus, Search } from 'lucide-react'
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
  CORPORATE_CONTRACT_STATUSES,
  CORPORATE_CONTRACT_STATUS_LABELS,
  getCorporateContractStatusBadgeVariant,
} from '../../shared/constants/domain'
import { formatDate } from '../../shared/utils/format'
import { useDebouncedValue } from '../../shared/utils/useDebouncedValue'
import { useExamCasesQuery } from '../reception/hooks'
import { CorporateContractFormModal } from './components/CorporateContractFormModal'
import { useCorporateContractsQuery } from './hooks'
import type { CorporateContractDto } from './types'

export function CorporateContractsPage() {
  const navigate = useNavigate()
  const [search, setSearch] = useState('')
  const debouncedSearch = useDebouncedValue(search, 250)
  const [statusFilter, setStatusFilter] = useState('')

  const [isModalOpen, setIsModalOpen] = useState(false)
  const [editingContract, setEditingContract] = useState<CorporateContractDto | null>(null)

  const contractsQuery = useCorporateContractsQuery({
    status: statusFilter || undefined,
    search: debouncedSearch.trim() || undefined,
  })
  const corpCasesQuery = useExamCasesQuery({ examMode: 'CORPORATE_BATCH' })

  const contracts = useMemo(() => contractsQuery.data ?? [], [contractsQuery.data])

  const progressMap = useMemo(() => {
    const map = new Map<string, { created: number; checkedIn: number }>()
    for (const c of corpCasesQuery.data ?? []) {
      if (!c.corporateContractId || c.status === 'CANCELLED') {
        continue
      }
      const prev = map.get(c.corporateContractId) ?? { created: 0, checkedIn: 0 }
      prev.created += 1
      if (c.status !== 'REGISTERED') {
        prev.checkedIn += 1
      }
      map.set(c.corporateContractId, prev)
    }
    return map
  }, [corpCasesQuery.data])

  const summary = useMemo(() => {
    const activeCount = contracts.filter((c) => c.status === 'ACTIVE').length
    const totalExpected = contracts.reduce((sum, c) => sum + c.expectedHeadcount, 0)
    const totalCreated = contracts.reduce(
      (sum, c) => sum + (progressMap.get(c.id)?.created ?? 0),
      0,
    )
    return {
      total: contracts.length,
      activeCount,
      totalExpected,
      totalCreated,
    }
  }, [contracts, progressMap])

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <span className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            VẬN HÀNH KSK · KHÁM ĐOÀN
          </span>
          <h1 className="mt-1 text-xl font-bold tracking-tight text-slate-900">
            Hợp đồng Khám đoàn &amp; Check-in
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            Quản lý hợp đồng doanh nghiệp, nhập danh sách nhân sự Excel và vận hành quầy tiếp đón
            ngày khám.
          </p>
        </div>

        <Button
          variant="primary"
          size="sm"
          leftIcon={<Plus className="h-3.5 w-3.5" />}
          onClick={() => {
            setEditingContract(null)
            setIsModalOpen(true)
          }}
        >
          Tạo hợp đồng mới
        </Button>
      </div>

      {/* Unified 3-cell Summary Strip */}
      <div className="grid grid-cols-1 divide-y divide-slate-200 rounded-md border border-[#E2E8F0] bg-white sm:grid-cols-3 sm:divide-x sm:divide-y-0">
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Tổng hợp đồng hiển thị</p>
          <p className="mt-1 font-mono text-[15px] font-semibold text-slate-900 tabular-nums">
            {summary.total} hợp đồng ({summary.activeCount} đang hiệu lực)
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Nhân sự dự kiến (tổng)</p>
          <p className="mt-1 font-mono text-[15px] font-semibold text-slate-900 tabular-nums">
            {summary.totalExpected} người
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Hồ sơ đã tạo từ Excel</p>
          <p className="mt-1 font-mono text-[15px] font-semibold text-[#0F766E] tabular-nums">
            {summary.totalCreated} hồ sơ
          </p>
        </div>
      </div>

      {/* Filter Bar */}
      <div className="grid grid-cols-1 gap-2.5 rounded-md border border-[#E2E8F0] bg-white p-3 sm:grid-cols-3">
        <div className="sm:col-span-2">
          <Input
            placeholder="Tìm mã hợp đồng, tên doanh nghiệp hoặc MST..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            leftElement={<Search className="h-3.5 w-3.5" />}
          />
        </div>
        <Select
          aria-label="Lọc trạng thái hợp đồng"
          value={statusFilter}
          onChange={(e) => setStatusFilter(e.target.value)}
          options={[
            { value: '', label: 'Tất cả trạng thái' },
            ...CORPORATE_CONTRACT_STATUSES.map((s) => ({
              value: s,
              label: CORPORATE_CONTRACT_STATUS_LABELS[s],
            })),
          ]}
        />
      </div>

      {contractsQuery.isLoading ? (
        <PageLoader message="Đang tải danh sách hợp đồng khám đoàn..." />
      ) : contractsQuery.isError ? (
        <Alert
          variant="error"
          title="Không tải được danh sách hợp đồng"
          action={
            <Button variant="outline" size="xs" onClick={() => void contractsQuery.refetch()}>
              Thử lại
            </Button>
          }
        >
          {extractApiErrorMessage(contractsQuery.error)}
        </Alert>
      ) : (
        <Card>
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Mã HĐ / MST</TableHead>
                <TableHead>Doanh nghiệp &amp; Liên hệ</TableHead>
                <TableHead>Gói Nam / Nữ mặc định</TableHead>
                <TableHead className="hidden 2xl:table-cell">Hiệu lực</TableHead>
                <TableHead className="text-right">Tiến độ nhân sự</TableHead>
                <TableHead>Trạng thái</TableHead>
                <TableHead className="text-right">Thao tác</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {contracts.length === 0 ? (
                <EmptyTableState
                  colSpan={7}
                  title="Chưa có hợp đồng khám đoàn nào"
                  description="Tạo hợp đồng doanh nghiệp mới để bắt đầu import danh sách Excel."
                  action={
                    <Button
                      variant="primary"
                      size="xs"
                      onClick={() => {
                        setEditingContract(null)
                        setIsModalOpen(true)
                      }}
                    >
                      Tạo hợp đồng mới
                    </Button>
                  }
                />
              ) : (
                contracts.map((contract) => {
                  const prog = progressMap.get(contract.id) ?? { created: 0, checkedIn: 0 }
                  return (
                    <TableRow key={contract.id}>
                      <TableCell className="whitespace-nowrap">
                        <Link
                          to={`/corporate-contracts/${contract.id}`}
                          className="block font-mono text-[12px] font-semibold text-[#0F766E] hover:underline"
                        >
                          {contract.contractCode}
                        </Link>
                        <p className="font-mono text-[11px] text-slate-400 tabular-nums">
                          MST: {contract.taxCode}
                        </p>
                      </TableCell>
                      <TableCell className="max-w-[260px]">
                        <p className="truncate font-medium text-slate-900" title={contract.companyName}>
                          {contract.companyName}
                        </p>
                        <p className="truncate text-[11.5px] text-slate-500">
                          {contract.contactPerson} ·{' '}
                          <span className="font-mono">{contract.contactPhone}</span>
                        </p>
                      </TableCell>
                      <TableCell className="max-w-[220px] text-[12px]">
                        <p className="truncate text-slate-700">
                          Nam:{' '}
                          <span className="font-mono font-medium">
                            {contract.defaultPackageMaleCode}
                          </span>
                        </p>
                        <p className="truncate text-slate-700">
                          Nữ:{' '}
                          <span className="font-mono font-medium">
                            {contract.defaultPackageFemaleCode}
                          </span>
                        </p>
                      </TableCell>
                      <TableCell className="hidden font-mono text-[11.5px] whitespace-nowrap text-slate-600 tabular-nums 2xl:table-cell">
                        {formatDate(contract.startDate)} → {formatDate(contract.endDate)}
                      </TableCell>
                      <TableCell className="text-right whitespace-nowrap">
                        <p className="font-mono text-[12.5px] font-semibold text-slate-900 tabular-nums">
                          {prog.created} / {contract.expectedHeadcount}
                        </p>
                        <p className="text-[11px] text-slate-500 tabular-nums">
                          {prog.checkedIn} đã check-in
                        </p>
                      </TableCell>
                      <TableCell>
                        <Badge
                          variant={getCorporateContractStatusBadgeVariant(contract.status)}
                          withDot
                        >
                          {CORPORATE_CONTRACT_STATUS_LABELS[contract.status]}
                        </Badge>
                      </TableCell>
                      <TableCell className="text-right whitespace-nowrap">
                        <div className="inline-flex items-center gap-1.5">
                          <Button
                            variant="outline"
                            size="xs"
                            leftIcon={<Edit2 className="h-3 w-3" />}
                            onClick={() => {
                              setEditingContract(contract)
                              setIsModalOpen(true)
                            }}
                          >
                            Sửa
                          </Button>
                          <Link
                            to={`/corporate-contracts/${contract.id}`}
                            className="inline-flex items-center gap-1 rounded-md border border-[#0F766E]/30 bg-[#F0FDFA] px-2.5 py-1 text-xs font-medium text-[#0F766E] transition-colors hover:bg-teal-100/60"
                          >
                            Mở quầy
                            <ArrowRight className="h-3 w-3" />
                          </Link>
                        </div>
                      </TableCell>
                    </TableRow>
                  )
                })
              )}
            </TableBody>
          </Table>
          <CardFooter>
            <span className="tabular-nums">Hiển thị {contracts.length} hợp đồng khám đoàn</span>
            <span className="text-[11px] text-slate-400">
              Theo ngày tạo mới nhất
            </span>
          </CardFooter>
        </Card>
      )}

      <CorporateContractFormModal
        isOpen={isModalOpen}
        onClose={() => setIsModalOpen(false)}
        editingContract={editingContract}
        onSaved={(saved) => {
          if (!editingContract) {
            navigate(`/corporate-contracts/${saved.id}`)
          }
        }}
      />
    </div>
  )
}

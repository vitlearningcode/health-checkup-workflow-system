import { Coins, Edit3, Plus, Search } from 'lucide-react'
import { useMemo, useState } from 'react'
import { useAuth } from '../../app/useAuth'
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
import {
  DIAGNOSTIC_CATEGORIES,
  DIAGNOSTIC_CATEGORY_LABELS,
  DIAGNOSTIC_RESULT_DATA_TYPE_LABELS,
} from '../../shared/constants/domain'
import { cn } from '../../shared/utils/cn'
import { formatCurrencyVnd } from '../../shared/utils/format'
import { DiagnosticServiceFormModal } from './components/DiagnosticServiceFormModal'
import { DiagnosticServicePriceModal } from './components/DiagnosticServicePriceModal'
import { useDiagnosticServicesQuery } from './hooks'
import type { DiagnosticServiceDto } from './types'

function formatNumericRange(
  min: number | null,
  max: number | null,
  unit: string | null,
): string | null {
  if (min === null && max === null) {
    return null
  }
  const suffix = unit ? ` ${unit}` : ''
  if (min !== null && max !== null) {
    return `${min}–${max}${suffix}`
  }
  if (min !== null) {
    return `≥ ${min}${suffix}`
  }
  return `≤ ${max}${suffix}`
}

export function DiagnosticServicesPage() {
  const { isAdmin } = useAuth()

  const [categoryFilter, setCategoryFilter] = useState<string>('')
  const [search, setSearch] = useState('')
  const [statusFilter, setStatusFilter] = useState<'all' | 'active' | 'inactive'>('all')

  const [isFormOpen, setIsFormOpen] = useState(false)
  const [editingService, setEditingService] = useState<DiagnosticServiceDto | null>(null)
  const [pricingService, setPricingService] = useState<DiagnosticServiceDto | null>(null)

  const servicesQuery = useDiagnosticServicesQuery()

  const allServices = useMemo(() => servicesQuery.data ?? [], [servicesQuery.data])

  const stats = useMemo(() => {
    let active = 0
    let numeric = 0
    for (const s of allServices) {
      if (s.isActive) active += 1
      if (s.resultDataType === 'NUMERIC') numeric += 1
    }
    return {
      total: allServices.length,
      active,
      numeric,
      other: allServices.length - numeric,
    }
  }, [allServices])

  const displayedServices = useMemo(() => {
    const kw = search.trim().toLowerCase()
    return allServices.filter((svc) => {
      if (categoryFilter && svc.category !== categoryFilter) {
        return false
      }
      if (statusFilter === 'active' && !svc.isActive) {
        return false
      }
      if (statusFilter === 'inactive' && svc.isActive) {
        return false
      }
      if (!kw) {
        return true
      }
      return (
        svc.serviceCode.toLowerCase().includes(kw) ||
        svc.serviceName.toLowerCase().includes(kw)
      )
    })
  }, [allServices, categoryFilter, statusFilter, search])

  const openCreate = () => {
    setEditingService(null)
    setIsFormOpen(true)
  }

  const openEdit = (service: DiagnosticServiceDto) => {
    setEditingService(service)
    setIsFormOpen(true)
  }

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <span className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            DANH MỤC &amp; ĐỊNH GIÁ
          </span>
          <h1 className="mt-1 text-xl font-bold tracking-tight text-slate-900">
            Danh mục &amp; Định giá Cận lâm sàng
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            Quản lý xét nghiệm Huyết học, Hóa sinh, Nước tiểu, CĐHA-TDCN (Mục III Mẫu 03) và ngưỡng
            tham chiếu Nam/Nữ.
          </p>
        </div>

        {isAdmin && (
          <Button
            variant="primary"
            size="sm"
            leftIcon={<Plus className="h-3.5 w-3.5" />}
            onClick={openCreate}
          >
            Thêm dịch vụ CLS
          </Button>
        )}
      </div>

      {/* Unified Summary Strip */}
      <div className="grid grid-cols-2 divide-x divide-y divide-slate-200 rounded-md border border-[#E2E8F0] bg-white sm:grid-cols-4 sm:divide-y-0">
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Tổng dịch vụ CLS</p>
          <p className="mt-1 text-[15px] font-semibold text-slate-900 tabular-nums">
            {stats.total} dịch vụ
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Đang hoạt động</p>
          <p className="mt-1 text-[15px] font-semibold text-emerald-700 tabular-nums">
            {stats.active}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Xét nghiệm định lượng</p>
          <p className="mt-1 text-[15px] font-semibold text-slate-900 tabular-nums">
            {stats.numeric} định lượng
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Panel &amp; Mô tả CĐHA</p>
          <p className="mt-1 text-[15px] font-semibold text-slate-900 tabular-nums">
            {stats.other} dịch vụ
          </p>
        </div>
      </div>

      <Card>
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-[#E2E8F0] px-4 py-3">
          <h2 className="text-[15px] font-bold tracking-tight text-slate-900">
            Danh sách dịch vụ cận lâm sàng
          </h2>

          {/* Segmented Category Filter */}
          <div className="flex flex-wrap items-center gap-1">
            <button
              type="button"
              onClick={() => setCategoryFilter('')}
              className={cn(
                'rounded-md border px-2.5 py-1 text-xs font-medium transition-colors',
                categoryFilter === ''
                  ? 'border-[#0F766E]/40 bg-[#F0FDFA] font-semibold text-[#0F766E]'
                  : 'border-[#E2E8F0] bg-white text-slate-600 hover:bg-slate-50 hover:text-slate-900',
              )}
            >
              Tất cả nhóm
            </button>
            {DIAGNOSTIC_CATEGORIES.map((cat) => (
              <button
                key={cat}
                type="button"
                onClick={() => setCategoryFilter(cat)}
                className={cn(
                  'rounded-md border px-2.5 py-1 text-xs font-medium transition-colors',
                  categoryFilter === cat
                    ? 'border-[#0F766E]/40 bg-[#F0FDFA] font-semibold text-[#0F766E]'
                    : 'border-[#E2E8F0] bg-white text-slate-600 hover:bg-slate-50 hover:text-slate-900',
                )}
              >
                {DIAGNOSTIC_CATEGORY_LABELS[cat]}
              </button>
            ))}
          </div>
        </div>

        {/* Search & Status Toolbar */}
        <div className="flex flex-wrap items-center justify-between gap-2.5 border-b border-[#E2E8F0] bg-white px-4 py-2.5">
          <div className="flex flex-1 flex-wrap items-center gap-2.5">
            <div className="w-full sm:w-72">
              <Input
                placeholder="Tìm mã hoặc tên dịch vụ CLS..."
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                leftElement={<Search className="h-3.5 w-3.5" />}
              />
            </div>
            <div className="w-full sm:w-48">
              <Select
                aria-label="Lọc trạng thái dịch vụ CLS"
                value={statusFilter}
                onChange={(e) =>
                  setStatusFilter(e.target.value as 'all' | 'active' | 'inactive')
                }
                options={[
                  { value: 'all', label: 'Mọi trạng thái' },
                  { value: 'active', label: 'Đang hoạt động' },
                  { value: 'inactive', label: 'Ngừng áp dụng' },
                ]}
              />
            </div>
          </div>

          <span className="font-mono text-xs text-slate-500 tabular-nums">
            {displayedServices.length} dịch vụ
          </span>
        </div>

        <CardContent className="p-0">
          {servicesQuery.isLoading ? (
            <div className="p-6">
              <PageLoader message="Đang tải danh mục dịch vụ cận lâm sàng..." />
            </div>
          ) : servicesQuery.isError ? (
            <div className="p-4">
              <Alert
                variant="error"
                title="Không tải được danh mục CLS"
                action={
                  <Button
                    variant="outline"
                    size="xs"
                    onClick={() => void servicesQuery.refetch()}
                  >
                    Thử tải lại
                  </Button>
                }
              >
                {extractApiErrorMessage(servicesQuery.error)}
              </Alert>
            </div>
          ) : (
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead className="w-10">TT</TableHead>
                  <TableHead>MÃ &amp; TÊN DỊCH VỤ CLS</TableHead>
                  <TableHead className="hidden w-40 2xl:table-cell">NHÓM CLS</TableHead>
                  <TableHead className="hidden w-28 2xl:table-cell">KIỂU KẾT QUẢ</TableHead>
                  <TableHead>NGƯỠNG THAM CHIẾU</TableHead>
                  <TableHead className="text-right">ĐƠN GIÁ LẺ</TableHead>
                  <TableHead>TRẠNG THÁI</TableHead>
                  {isAdmin && <TableHead className="text-right">THAO TÁC</TableHead>}
                </TableRow>
              </TableHeader>
              <TableBody>
                {displayedServices.length === 0 ? (
                  <EmptyTableState
                    colSpan={isAdmin ? 8 : 7}
                    title="Không có dịch vụ CLS phù hợp"
                    description="Thử chọn nhóm cận lâm sàng khác hoặc xóa từ khóa tìm kiếm."
                  />
                ) : (
                  displayedServices.map((svc, idx) => {
                    const maleRange = formatNumericRange(
                      svc.refMinMale,
                      svc.refMaxMale,
                      svc.unit,
                    )
                    const femaleRange = formatNumericRange(
                      svc.refMinFemale,
                      svc.refMaxFemale,
                      svc.unit,
                    )

                    let refSummary = svc.refTextNormal ?? '—'
                    if (maleRange || femaleRange) {
                      if (maleRange === femaleRange && maleRange) {
                        refSummary = `Chung: ${maleRange}`
                      } else {
                        const segments: string[] = []
                        if (maleRange) segments.push(`Nam: ${maleRange}`)
                        if (femaleRange) segments.push(`Nữ: ${femaleRange}`)
                        refSummary = segments.join(' · ')
                      }
                    }

                    return (
                      <TableRow key={svc.id}>
                        <TableCell className="font-mono text-xs text-slate-400 tabular-nums">
                          {String(idx + 1).padStart(2, '0')}
                        </TableCell>
                        <TableCell>
                          <p className="font-mono text-xs font-medium text-slate-900">
                            {svc.serviceCode}
                            {svc.unit ? (
                              <span className="ml-1.5 font-sans text-slate-400">
                                ({svc.unit})
                              </span>
                            ) : null}
                          </p>
                          <p
                            className="line-clamp-1 text-[13px] text-slate-700"
                            title={svc.serviceName}
                          >
                            {svc.serviceName}
                          </p>
                          <p className="text-[11px] text-slate-400 2xl:hidden">
                            {DIAGNOSTIC_CATEGORY_LABELS[svc.category]}
                          </p>
                        </TableCell>
                        <TableCell className="hidden whitespace-nowrap text-slate-700 2xl:table-cell">
                          {DIAGNOSTIC_CATEGORY_LABELS[svc.category]}
                        </TableCell>
                        <TableCell className="hidden text-[11.5px] whitespace-nowrap text-slate-600 2xl:table-cell">
                          {DIAGNOSTIC_RESULT_DATA_TYPE_LABELS[svc.resultDataType]}
                        </TableCell>
                        <TableCell className="max-w-[200px] text-[12.5px] text-slate-600 tabular-nums">
                          <span className="line-clamp-1" title={refSummary}>
                            {refSummary}
                          </span>
                        </TableCell>
                        <TableCell className="text-right font-mono text-xs font-semibold text-slate-900 tabular-nums">
                          {formatCurrencyVnd(svc.defaultPrice)}
                        </TableCell>
                        <TableCell>
                          <Badge variant={svc.isActive ? 'active' : 'retired'} withDot>
                            {svc.isActive ? 'Hoạt động' : 'Ngừng áp dụng'}
                          </Badge>
                        </TableCell>
                        {isAdmin && (
                          <TableCell className="text-right whitespace-nowrap">
                            <div className="inline-flex items-center gap-1.5">
                              <Button
                                variant="secondary"
                                size="xs"
                                leftIcon={<Coins className="h-3.5 w-3.5" />}
                                onClick={() => setPricingService(svc)}
                              >
                                Đổi giá
                              </Button>
                              <Button
                                variant="outline"
                                size="xs"
                                leftIcon={<Edit3 className="h-3.5 w-3.5" />}
                                onClick={() => openEdit(svc)}
                              >
                                Sửa
                              </Button>
                            </div>
                          </TableCell>
                        )}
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
            Hiển thị <strong className="font-semibold text-slate-700">{displayedServices.length}</strong>{' '}
            / <strong className="font-semibold text-slate-700">{stats.total}</strong> dịch vụ CLS
          </span>
          <span className="font-mono text-[11.5px] text-slate-400">
            MỤC III · MẪU SỐ 03
          </span>
        </div>
      </Card>

      {isAdmin && (
        <>
          <DiagnosticServiceFormModal
            isOpen={isFormOpen}
            onClose={() => setIsFormOpen(false)}
            editingService={editingService}
          />

          <DiagnosticServicePriceModal
            service={pricingService}
            onClose={() => setPricingService(null)}
          />
        </>
      )}
    </div>
  )
}

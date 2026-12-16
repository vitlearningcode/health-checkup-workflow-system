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
   type BadgeVariant,
} from '../../shared/components/ui'
import {
  DIAGNOSTIC_CATEGORIES,
  DIAGNOSTIC_CATEGORY_LABELS,
  DIAGNOSTIC_RESULT_DATA_TYPE_LABELS,
  type DiagnosticCategory,
} from '../../shared/constants/domain'
import { cn } from '../../shared/utils/cn'
import { formatCurrencyVnd } from '../../shared/utils/format'
import { DiagnosticServiceFormModal } from './components/DiagnosticServiceFormModal'
import { DiagnosticServicePriceModal } from './components/DiagnosticServicePriceModal'
import { useDiagnosticServicesQuery } from './hooks'
import type { DiagnosticServiceDto } from './types'

const categoryBadgeVariants: Record<DiagnosticCategory, BadgeVariant> = {
  HEMATOLOGY: 'danger',
  BIOCHEMISTRY: 'teal',
  URINALYSIS: 'draft',
  IMAGING: 'purple',
}

function formatNumericRange(min: number | null, max: number | null, unit: string | null): string | null {
  if (min === null && max === null) {
    return null
  }
  const suffix = unit ? ` ${unit}` : ''
  if (min !== null && max !== null) {
    return `${min} – ${max}${suffix}`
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

  const queryParams = useMemo(
    () => ({
      category: categoryFilter || undefined,
      activeOnly: statusFilter === 'active' ? true : undefined,
      search: search.trim() || undefined,
    }),
    [categoryFilter, statusFilter, search],
  )

  const servicesQuery = useDiagnosticServicesQuery(queryParams)

  const displayedServices = useMemo(() => {
    const list = servicesQuery.data ?? []
    if (statusFilter === 'inactive') {
      return list.filter((s) => !s.isActive)
    }
    return list
  }, [servicesQuery.data, statusFilter])

  const openCreate = () => {
    setEditingService(null)
    setIsFormOpen(true)
  }

  const openEdit = (service: DiagnosticServiceDto) => {
    setEditingService(service)
    setIsFormOpen(true)
  }

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <div className="flex items-center gap-2">
            <h1 className="text-lg font-bold text-slate-900">
              Danh mục &amp; Định giá Cận lâm sàng
            </h1>
            {!isAdmin && <Badge variant="retired">Chế độ tra cứu</Badge>}
          </div>
          <p className="text-xs text-slate-500">
            Quản lý xét nghiệm Huyết học, Hóa sinh, Nước tiểu, CĐHA-TDCN (Mục III Mẫu 03) và ngưỡng
            tham chiếu Nam/Nữ.
          </p>
        </div>

        {isAdmin && (
          <Button
            variant="primary"
            leftIcon={<Plus className="h-4 w-4" />}
            onClick={openCreate}
          >
            Thêm dịch vụ CLS
          </Button>
        )}
      </div>

      {/* Category Filter Pills */}
      <div className="flex flex-wrap items-center gap-2">
        <button
          type="button"
          onClick={() => setCategoryFilter('')}
          className={cn(
            'rounded-lg border px-3 py-1.5 text-xs font-medium transition-colors',
            categoryFilter === ''
              ? 'border-teal-700 bg-teal-700 text-white'
              : 'border-slate-200 bg-white text-slate-700 hover:bg-slate-50',
          )}
        >
          Tất cả nhóm CLS
        </button>
        {DIAGNOSTIC_CATEGORIES.map((cat) => (
          <button
            key={cat}
            type="button"
            onClick={() => setCategoryFilter(cat)}
            className={cn(
              'rounded-lg border px-3 py-1.5 text-xs font-medium transition-colors',
              categoryFilter === cat
                ? 'border-teal-700 bg-teal-700 text-white'
                : 'border-slate-200 bg-white text-slate-700 hover:bg-slate-50',
            )}
          >
            {DIAGNOSTIC_CATEGORY_LABELS[cat]}
          </button>
        ))}
      </div>

      <Card>
        <CardHeader className="bg-slate-50/50">
          <div>
            <CardTitle>Danh sách dịch vụ cận lâm sàng</CardTitle>
            <CardDescription>
              Tổng số hiển thị: {displayedServices.length} dịch vụ
            </CardDescription>
          </div>

          <div className="flex w-full flex-col gap-2.5 sm:w-auto sm:flex-row sm:items-center">
            <div className="w-full sm:w-64">
              <Input
                placeholder="Tìm mã hoặc tên dịch vụ CLS..."
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                leftElement={<Search className="h-4 w-4" />}
              />
            </div>
            <div className="w-full sm:w-44">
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
        </CardHeader>

        <CardContent className="p-0">
          {servicesQuery.isLoading ? (
            <div className="p-6">
              <PageLoader message="Đang tải danh mục dịch vụ cận lâm sàng..." />
            </div>
          ) : servicesQuery.isError ? (
            <div className="p-5">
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
                  <TableHead>Mã CLS</TableHead>
                  <TableHead>Tên dịch vụ</TableHead>
                  <TableHead>Nhóm CLS</TableHead>
                  <TableHead>Kiểu kết quả</TableHead>
                  <TableHead>Ngưỡng tham chiếu bình thường</TableHead>
                  <TableHead className="text-right">Đơn giá mặc định</TableHead>
                  <TableHead>Trạng thái</TableHead>
                  {isAdmin && <TableHead className="text-right">Thao tác</TableHead>}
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
                  displayedServices.map((svc) => {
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

                    return (
                      <TableRow key={svc.id}>
                        <TableCell className="font-mono text-xs font-semibold text-teal-800">
                          {svc.serviceCode}
                        </TableCell>
                        <TableCell>
                          <p className="font-semibold text-slate-900">{svc.serviceName}</p>
                          {svc.unit && (
                            <p className="text-xs text-slate-500">Đơn vị: {svc.unit}</p>
                          )}
                        </TableCell>
                        <TableCell>
                          <Badge variant={categoryBadgeVariants[svc.category]}>
                            {DIAGNOSTIC_CATEGORY_LABELS[svc.category]}
                          </Badge>
                        </TableCell>
                        <TableCell>
                          <Badge variant="retired">
                            {DIAGNOSTIC_RESULT_DATA_TYPE_LABELS[svc.resultDataType]}
                          </Badge>
                        </TableCell>
                        <TableCell className="max-w-xs text-xs text-slate-600">
                          {maleRange || femaleRange ? (
                            <div className="space-y-0.5">
                              {maleRange === femaleRange ? (
                                <p>
                                  Chung: <span className="font-medium text-slate-800">{maleRange}</span>
                                </p>
                              ) : (
                                <>
                                  {maleRange && (
                                    <p>
                                      Nam: <span className="font-medium text-slate-800">{maleRange}</span>
                                    </p>
                                  )}
                                  {femaleRange && (
                                    <p>
                                      Nữ: <span className="font-medium text-slate-800">{femaleRange}</span>
                                    </p>
                                  )}
                                </>
                              )}
                              {svc.refTextNormal && (
                                <p className="text-[11px] text-slate-500">{svc.refTextNormal}</p>
                              )}
                            </div>
                          ) : (
                            <span className="text-slate-600">{svc.refTextNormal ?? '—'}</span>
                          )}
                        </TableCell>
                        <TableCell className="text-right font-semibold text-slate-900">
                          {formatCurrencyVnd(svc.defaultPrice)}
                        </TableCell>
                        <TableCell>
                          <Badge variant={svc.isActive ? 'active' : 'retired'}>
                            {svc.isActive ? 'Đang hoạt động' : 'Ngừng áp dụng'}
                          </Badge>
                        </TableCell>
                        {isAdmin && (
                          <TableCell className="text-right">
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

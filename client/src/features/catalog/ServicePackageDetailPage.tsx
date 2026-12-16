import {
  Edit3,
  Plus,
  Trash2,
} from 'lucide-react'
import { useMemo, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { useAuth } from '../../app/useAuth'
import { extractApiErrorMessage } from '../../shared/api/problemDetails'
import {
  Alert,
  Badge,
  Button,
  Card,
  CardContent,
  ConfirmDialog,
  EmptyTableState,
  PageLoader,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
  useToast,
} from '../../shared/components/ui'
import {
  APPLICABLE_GENDER_LABELS,
  EXAM_PURPOSE_LABELS,
  type ApplicableGender,
  type ServicePackageItemType,
} from '../../shared/constants/domain'
import { formatCurrencyVnd } from '../../shared/utils/format'
import { AddPackageItemModal } from './components/AddPackageItemModal'
import { ServicePackageFormModal } from './components/ServicePackageFormModal'
import {
  useRemoveServicePackageItemMutation,
  useServicePackageDetailQuery,
} from './hooks'
import { computeSavingsInfo } from './schemas'
import type { ServicePackageItemDto } from './types'

function formatGenderShort(gender: ApplicableGender): string {
  if (gender === 'FEMALE') return 'Chỉ Nữ'
  if (gender === 'MALE') return 'Chỉ Nam'
  return 'Tất cả'
}

export function ServicePackageDetailPage() {
  const { id } = useParams<{ id: string }>()
  const { isAdmin } = useAuth()
  const toast = useToast()

  const [isEditPackageOpen, setIsEditPackageOpen] = useState(false)
  const [addingItemType, setAddingItemType] =
    useState<ServicePackageItemType | null>(null)
  const [removingItem, setRemovingItem] = useState<ServicePackageItemDto | null>(
    null,
  )

  const detailQuery = useServicePackageDetailQuery(id)
  const removeItemMutation = useRemoveServicePackageItemMutation(id ?? '')

  const pkg = detailQuery.data

  const { clinicalItems, diagnosticItems, clinicalSubtotal, diagnosticSubtotal } =
    useMemo(() => {
      const items = pkg?.items ?? []
      const clinical = items.filter((i) => i.itemType === 'CLINICAL_SPECIALTY')
      const diagnostic = items.filter((i) => i.itemType === 'DIAGNOSTIC_SERVICE')
      return {
        clinicalItems: clinical,
        diagnosticItems: diagnostic,
        clinicalSubtotal: clinical.reduce((sum, i) => sum + i.itemPriceSnapshot, 0),
        diagnosticSubtotal: diagnostic.reduce((sum, i) => sum + i.itemPriceSnapshot, 0),
      }
    }, [pkg?.items])

  const handleConfirmRemove = async () => {
    if (!removingItem) {
      return
    }
    try {
      await removeItemMutation.mutateAsync(removingItem.id)
      toast.success(
        `Đã xóa "${removingItem.itemName ?? removingItem.itemCode ?? 'hạng mục'}" khỏi gói khám.`,
      )
      setRemovingItem(null)
    } catch (err: unknown) {
      toast.error(
        extractApiErrorMessage(err, 'Không thể xóa hạng mục khỏi gói khám.'),
      )
    }
  }

  if (detailQuery.isLoading) {
    return <PageLoader message="Đang tải chi tiết gói khám dịch vụ..." />
  }

  if (detailQuery.isError || !pkg) {
    return (
      <div className="space-y-4">
        <Link
          to="/catalog/service-packages"
          className="inline-flex items-center gap-1.5 text-xs font-semibold text-[#0F766E] hover:underline"
        >
          ← Quay lại danh sách gói khám
        </Link>
        <Alert
          variant="error"
          title="Không tải được chi tiết gói khám"
          action={
            <Button
              variant="outline"
              size="xs"
              onClick={() => void detailQuery.refetch()}
            >
              Thử tải lại
            </Button>
          }
        >
          {extractApiErrorMessage(detailQuery.error, 'Gói khám không tồn tại.')}
        </Alert>
      </div>
    )
  }

  const { diff, percent } = computeSavingsInfo(pkg.basePrice, pkg.totalRetailPrice)

  return (
    <div className="space-y-4">
      {/* Header */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <div className="flex flex-wrap items-center gap-2.5">
            <span className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
              CHI TIẾT GÓI KHÁM DỊCH VỤ
            </span>
            <Badge variant={pkg.isActive ? 'active' : 'retired'} withDot>
              {pkg.isActive ? 'Đang mở bán' : 'Tạm ngưng'}
            </Badge>
          </div>
          <h1 className="mt-1 text-xl font-bold tracking-tight text-slate-900">
            {pkg.packageName}
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            <span className="font-mono font-medium text-slate-700">{pkg.packageCode}</span>
            <span className="mx-1.5 text-slate-300">·</span>
            <span>{EXAM_PURPOSE_LABELS[pkg.purposeType] ?? pkg.purposeType}</span>
            <span className="mx-1.5 text-slate-300">·</span>
            <span>{APPLICABLE_GENDER_LABELS[pkg.applicableGender]}</span>
            {pkg.templateFormCode && (
              <>
                <span className="mx-1.5 text-slate-300">·</span>
                <span className="font-mono">
                  {pkg.templateFormCode} v{pkg.templateVersionNo}
                </span>
              </>
            )}
          </p>
        </div>

        {isAdmin && (
          <Button
            variant="outline"
            size="sm"
            leftIcon={<Edit3 className="h-3.5 w-3.5" />}
            onClick={() => setIsEditPackageOpen(true)}
          >
            Sửa thông tin gói
          </Button>
        )}
      </div>

      {/* 4-Column Unified Financial Summary Strip */}
      <div className="grid grid-cols-1 divide-y divide-slate-200 rounded-md border border-[#E2E8F0] bg-white sm:grid-cols-2 sm:divide-y-0 lg:grid-cols-4 lg:divide-x">
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Giá trọn gói niêm yết</p>
          <p className="mt-1 font-mono text-[16px] font-semibold text-[#0F766E] tabular-nums">
            {formatCurrencyVnd(pkg.basePrice)}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Tổng giá lẻ cấu thành</p>
          <p className="mt-1 font-mono text-[16px] font-semibold text-slate-900 tabular-nums">
            {formatCurrencyVnd(pkg.totalRetailPrice)}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Mức ưu đãi / Tiết kiệm</p>
          <p className="mt-1 font-mono text-[14px] font-semibold tabular-nums">
            {pkg.totalRetailPrice === 0 ? (
              <span className="font-sans font-normal text-slate-400">Chưa có hạng mục</span>
            ) : diff > 0 ? (
              <span className="text-emerald-700">
                -{formatCurrencyVnd(diff)} (-{percent}%)
              </span>
            ) : diff === 0 ? (
              <span className="text-slate-700">0 đ (Bằng giá lẻ)</span>
            ) : (
              <span className="text-amber-700">+{formatCurrencyVnd(Math.abs(diff))}</span>
            )}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Cơ cấu hạng mục</p>
          <p className="mt-1 text-[14px] font-semibold text-slate-900 tabular-nums">
            {clinicalItems.length} khoa lá / {diagnosticItems.length} CLS
          </p>
        </div>
      </div>

      {/* Table 1: Clinical Specialties */}
      <Card>
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-[#E2E8F0] px-4 py-3">
          <div>
            <h2 className="text-[15px] font-bold tracking-tight text-slate-900">
              1. Danh sách Chuyên khoa Lâm sàng
            </h2>
            <p className="mt-0.5 text-xs text-slate-500">
              Tổng cộng giá lẻ nhóm chuyên khoa:{' '}
              <span className="font-mono font-semibold text-slate-800 tabular-nums">
                {formatCurrencyVnd(clinicalSubtotal)}
              </span>
            </p>
          </div>

          {isAdmin && (
            <Button
              variant="secondary"
              size="sm"
              leftIcon={<Plus className="h-3.5 w-3.5" />}
              onClick={() => setAddingItemType('CLINICAL_SPECIALTY')}
            >
              Thêm chuyên khoa
            </Button>
          )}
        </div>

        <CardContent className="p-0">
          <PackageItemsTable
            items={clinicalItems}
            isAdmin={isAdmin}
            emptyTitle="Chưa có chuyên khoa lâm sàng trong gói"
            onRemove={setRemovingItem}
          />
        </CardContent>

        <div className="flex items-center justify-between rounded-b-md border-t border-[#E2E8F0] bg-[#FAFBFC] px-4 py-2.5 text-xs text-slate-500">
          <span className="tabular-nums">
            Hiển thị <strong className="font-semibold text-slate-700">{clinicalItems.length}</strong>{' '}
            chuyên khoa lá
          </span>
          <span className="font-mono text-slate-700 tabular-nums">
            Tạm tính: {formatCurrencyVnd(clinicalSubtotal)}
          </span>
        </div>
      </Card>

      {/* Table 2: Diagnostic Services */}
      <Card>
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-[#E2E8F0] px-4 py-3">
          <div>
            <h2 className="text-[15px] font-bold tracking-tight text-slate-900">
              2. Danh sách Dịch vụ Cận lâm sàng
            </h2>
            <p className="mt-0.5 text-xs text-slate-500">
              Tổng cộng giá lẻ nhóm cận lâm sàng:{' '}
              <span className="font-mono font-semibold text-slate-800 tabular-nums">
                {formatCurrencyVnd(diagnosticSubtotal)}
              </span>
            </p>
          </div>

          {isAdmin && (
            <Button
              variant="secondary"
              size="sm"
              leftIcon={<Plus className="h-3.5 w-3.5" />}
              onClick={() => setAddingItemType('DIAGNOSTIC_SERVICE')}
            >
              Thêm dịch vụ CLS
            </Button>
          )}
        </div>

        <CardContent className="p-0">
          <PackageItemsTable
            items={diagnosticItems}
            isAdmin={isAdmin}
            emptyTitle="Chưa có dịch vụ cận lâm sàng trong gói"
            onRemove={setRemovingItem}
          />
        </CardContent>

        <div className="flex items-center justify-between rounded-b-md border-t border-[#E2E8F0] bg-[#FAFBFC] px-4 py-2.5 text-xs text-slate-500">
          <span className="tabular-nums">
            Hiển thị <strong className="font-semibold text-slate-700">{diagnosticItems.length}</strong>{' '}
            dịch vụ cận lâm sàng
          </span>
          <span className="font-mono text-slate-700 tabular-nums">
            Tạm tính: {formatCurrencyVnd(diagnosticSubtotal)}
          </span>
        </div>
      </Card>

      {isAdmin && (
        <>
          <ServicePackageFormModal
            isOpen={isEditPackageOpen}
            onClose={() => setIsEditPackageOpen(false)}
            editingPackage={pkg}
          />

          <AddPackageItemModal
            isOpen={Boolean(addingItemType)}
            onClose={() => setAddingItemType(null)}
            packageId={pkg.id}
            defaultItemType={addingItemType ?? 'CLINICAL_SPECIALTY'}
            existingItems={pkg.items}
          />

          <ConfirmDialog
            isOpen={Boolean(removingItem)}
            onClose={() => setRemovingItem(null)}
            onConfirm={handleConfirmRemove}
            isLoading={removeItemMutation.isPending}
            title="Xóa hạng mục khỏi gói khám"
            confirmText="Xóa hạng mục"
            confirmVariant="danger"
            message={
              removingItem ? (
                <span>
                  Xóa hạng mục{' '}
                  <strong>{removingItem.itemName ?? removingItem.itemCode}</strong> khỏi
                  gói khám <strong>{pkg.packageName}</strong>?
                </span>
              ) : null
            }
          />
        </>
      )}
    </div>
  )
}

function PackageItemsTable({
  items,
  isAdmin,
  emptyTitle,
  onRemove,
}: {
  items: readonly ServicePackageItemDto[]
  isAdmin: boolean
  emptyTitle: string
  onRemove: (item: ServicePackageItemDto) => void
}) {
  return (
    <Table>
      <TableHeader>
        <TableRow>
          <TableHead className="w-12">TT</TableHead>
          <TableHead className="w-44">MÃ HẠNG MỤC</TableHead>
          <TableHead>TÊN CHUYÊN KHOA / DỊCH VỤ</TableHead>
          <TableHead>ÁP DỤNG &amp; QUY TẮC KHÁM</TableHead>
          <TableHead className="text-right">GIÁ LẺ CẤU THÀNH</TableHead>
          {isAdmin && <TableHead className="w-24 text-right">THAO TÁC</TableHead>}
        </TableRow>
      </TableHeader>
      <TableBody>
        {items.length === 0 ? (
          <EmptyTableState
            colSpan={isAdmin ? 6 : 5}
            title={emptyTitle}
            description="Các hạng mục trong gói sẽ tự động sinh bàn khám và chỉ định CLS khi tiếp đón."
          />
        ) : (
          items.map((item, idx) => (
            <TableRow key={item.id}>
              <TableCell className="font-mono text-xs text-slate-400 tabular-nums">
                {String(idx + 1).padStart(2, '0')}
              </TableCell>
              <TableCell className="font-mono text-xs font-medium text-slate-900">
                {item.itemCode ?? '—'}
              </TableCell>
              <TableCell className="font-medium text-slate-800">
                {item.itemName ?? '—'}
              </TableCell>
              <TableCell className="text-[12.5px] whitespace-nowrap">
                <span
                  className={
                    item.applicableGender !== 'ALL'
                      ? 'font-medium text-slate-900'
                      : 'text-slate-600'
                  }
                >
                  {formatGenderShort(item.applicableGender)}
                </span>
                <span className="mx-1.5 text-slate-300">·</span>
                <span className={item.isRequired ? 'text-slate-700' : 'text-slate-500'}>
                  {item.isRequired ? 'Bắt buộc' : 'Tùy chọn'}
                </span>
                {item.allowExemption && (
                  <>
                    <span className="mx-1.5 text-slate-300">·</span>
                    <span className="text-[#0F766E]">Cho phép miễn khám</span>
                  </>
                )}
              </TableCell>
              <TableCell className="text-right font-mono text-xs font-semibold text-slate-900 tabular-nums">
                {formatCurrencyVnd(item.itemPriceSnapshot)}
              </TableCell>
              {isAdmin && (
                <TableCell className="text-right">
                  <Button
                    variant="ghost"
                    size="xs"
                    className="text-red-600 hover:bg-red-50 hover:text-red-700"
                    leftIcon={<Trash2 className="h-3.5 w-3.5" />}
                    onClick={() => onRemove(item)}
                  >
                    Xóa
                  </Button>
                </TableCell>
              )}
            </TableRow>
          ))
        )}
      </TableBody>
    </Table>
  )
}

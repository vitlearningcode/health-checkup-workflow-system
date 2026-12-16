import {
  ArrowLeft,
  Edit3,
  FlaskConical,
  Plus,
  Stethoscope,
  Trash2,
  TrendingDown,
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
  CardDescription,
  CardHeader,
  CardTitle,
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
          className="inline-flex items-center gap-1.5 text-xs font-semibold text-teal-700 hover:text-teal-800"
        >
          <ArrowLeft className="h-4 w-4" />
          Quay lại danh sách gói khám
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
    <div className="space-y-5">
      {/* Header */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="space-y-1">
          <Link
            to="/catalog/service-packages"
            className="inline-flex items-center gap-1.5 text-xs font-semibold text-teal-700 hover:text-teal-800"
          >
            <ArrowLeft className="h-3.5 w-3.5" />
            Danh sách gói khám dịch vụ
          </Link>
          <div className="flex flex-wrap items-center gap-2">
            <h1 className="text-lg font-bold text-slate-900">{pkg.packageName}</h1>
            <Badge variant={pkg.isActive ? 'active' : 'retired'}>
              {pkg.isActive ? 'Đang mở bán' : 'Tạm ngưng'}
            </Badge>
          </div>
          <p className="text-xs text-slate-600">
            Mã gói: <span className="font-mono font-semibold">{pkg.packageCode}</span> • Mục
            đích: <strong>{EXAM_PURPOSE_LABELS[pkg.purposeType] ?? pkg.purposeType}</strong> • Giới
            tính: <strong>{APPLICABLE_GENDER_LABELS[pkg.applicableGender]}</strong>
            {pkg.templateFormCode && (
              <>
                {' '}
                • Biểu mẫu:{' '}
                <span className="font-mono font-medium">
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
            leftIcon={<Edit3 className="h-4 w-4" />}
            onClick={() => setIsEditPackageOpen(true)}
          >
            Sửa thông tin gói
          </Button>
        )}
      </div>

      {/* Pricing Summary Cards */}
      <div className="grid grid-cols-1 gap-3.5 sm:grid-cols-2 lg:grid-cols-4">
        <Card className="border-teal-200 bg-teal-50/40">
          <CardContent className="p-4">
            <p className="text-xs font-medium text-teal-900">
              Giá trọn gói niêm yết (basePrice)
            </p>
            <p className="mt-1 text-xl font-extrabold text-teal-800">
              {formatCurrencyVnd(pkg.basePrice)}
            </p>
          </CardContent>
        </Card>

        <Card>
          <CardContent className="p-4">
            <p className="text-xs text-slate-500">
              Tổng giá lẻ cấu thành (totalRetailPrice)
            </p>
            <p className="mt-1 text-xl font-bold text-slate-800">
              {formatCurrencyVnd(pkg.totalRetailPrice)}
            </p>
          </CardContent>
        </Card>

        <Card>
          <CardContent className="p-4">
            <p className="text-xs text-slate-500">Mức ưu đãi / Tiết kiệm</p>
            <div className="mt-1.5">
              {pkg.totalRetailPrice === 0 ? (
                <span className="text-xs text-slate-400">Chưa có hạng mục</span>
              ) : diff > 0 ? (
                <div className="flex items-center gap-1.5">
                  <span className="text-base font-bold text-emerald-700">
                    {formatCurrencyVnd(diff)}
                  </span>
                  <Badge variant="active">
                    <TrendingDown className="h-3 w-3" />-{percent}%
                  </Badge>
                </div>
              ) : diff === 0 ? (
                <span className="text-sm font-semibold text-slate-700">
                  0 đ (Bằng giá lẻ)
                </span>
              ) : (
                <span className="text-sm font-semibold text-amber-700">
                  +{formatCurrencyVnd(Math.abs(diff))} so với giá lẻ
                </span>
              )}
            </div>
          </CardContent>
        </Card>

        <Card>
          <CardContent className="p-4">
            <p className="text-xs text-slate-500">Tổng số hạng mục trong gói</p>
            <p className="mt-1 text-sm font-bold text-slate-900">
              {clinicalItems.length} chuyên khoa • {diagnosticItems.length} CLS
            </p>
            <p className="mt-0.5 text-[11px] text-slate-500">
              Tổng cộng {pkg.items.length} dịch vụ thành phần
            </p>
          </CardContent>
        </Card>
      </div>

      {/* Table 1: Clinical Specialties */}
      <Card>
        <CardHeader className="bg-slate-50/50">
          <div className="flex items-center gap-2.5">
            <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-teal-50 text-teal-700">
              <Stethoscope className="h-4 w-4" />
            </div>
            <div>
              <CardTitle>
                1. Danh sách Chuyên khoa Lâm sàng ({clinicalItems.length})
              </CardTitle>
              <CardDescription>
                Tổng giá lẻ nhóm lâm sàng: {formatCurrencyVnd(clinicalSubtotal)}
              </CardDescription>
            </div>
          </div>

          {isAdmin && (
            <Button
              variant="secondary"
              size="sm"
              leftIcon={<Plus className="h-4 w-4" />}
              onClick={() => setAddingItemType('CLINICAL_SPECIALTY')}
            >
              Thêm chuyên khoa
            </Button>
          )}
        </CardHeader>

        <CardContent className="p-0">
          <PackageItemsTable
            items={clinicalItems}
            isAdmin={isAdmin}
            emptyTitle="Chưa có chuyên khoa lâm sàng trong gói"
            onRemove={setRemovingItem}
          />
        </CardContent>
      </Card>

      {/* Table 2: Diagnostic Services */}
      <Card>
        <CardHeader className="bg-slate-50/50">
          <div className="flex items-center gap-2.5">
            <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-indigo-50 text-indigo-700">
              <FlaskConical className="h-4 w-4" />
            </div>
            <div>
              <CardTitle>
                2. Danh sách Dịch vụ Cận lâm sàng ({diagnosticItems.length})
              </CardTitle>
              <CardDescription>
                Tổng giá lẻ nhóm cận lâm sàng: {formatCurrencyVnd(diagnosticSubtotal)}
              </CardDescription>
            </div>
          </div>

          {isAdmin && (
            <Button
              variant="secondary"
              size="sm"
              leftIcon={<Plus className="h-4 w-4" />}
              onClick={() => setAddingItemType('DIAGNOSTIC_SERVICE')}
            >
              Thêm dịch vụ CLS
            </Button>
          )}
        </CardHeader>

        <CardContent className="p-0">
          <PackageItemsTable
            items={diagnosticItems}
            isAdmin={isAdmin}
            emptyTitle="Chưa có dịch vụ cận lâm sàng trong gói"
            onRemove={setRemovingItem}
          />
        </CardContent>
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
          <TableHead>Mã hạng mục</TableHead>
          <TableHead>Tên chuyên khoa / dịch vụ</TableHead>
          <TableHead>Giới tính áp dụng</TableHead>
          <TableHead>Quy tắc khám</TableHead>
          <TableHead className="text-right">Giá lẻ cấu thành</TableHead>
          {isAdmin && <TableHead className="text-right">Thao tác</TableHead>}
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
          items.map((item) => (
            <TableRow key={item.id}>
              <TableCell className="font-mono text-xs font-semibold text-teal-800">
                {item.itemCode ?? '—'}
              </TableCell>
              <TableCell className="font-medium text-slate-900">
                {item.itemName ?? '—'}
              </TableCell>
              <TableCell>
                <Badge
                  variant={
                    item.applicableGender === 'FEMALE'
                      ? 'purple'
                      : item.applicableGender === 'MALE'
                        ? 'info'
                        : 'retired'
                  }
                >
                  {APPLICABLE_GENDER_LABELS[item.applicableGender]}
                </Badge>
              </TableCell>
              <TableCell>
                <div className="flex flex-wrap items-center gap-1.5">
                  <Badge variant={item.isRequired ? 'teal' : 'retired'}>
                    {item.isRequired ? 'Bắt buộc' : 'Tùy chọn'}
                  </Badge>
                  {item.allowExemption && (
                    <Badge variant="draft">Cho phép miễn khám</Badge>
                  )}
                </div>
              </TableCell>
              <TableCell className="text-right font-semibold text-slate-900">
                {formatCurrencyVnd(item.itemPriceSnapshot)}
              </TableCell>
              {isAdmin && (
                <TableCell className="text-right">
                  <Button
                    variant="ghost"
                    size="xs"
                    className="text-rose-600 hover:bg-rose-50 hover:text-rose-700"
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

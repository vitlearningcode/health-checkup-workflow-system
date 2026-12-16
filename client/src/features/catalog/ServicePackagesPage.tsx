import {
  ArrowRight,
  FlaskConical,
  Package,
  Plus,
  Search,
  Stethoscope,
  TrendingDown,
} from 'lucide-react'
import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { useAuth } from '../../app/useAuth'
import { extractApiErrorMessage } from '../../shared/api/problemDetails'
import {
  Alert,
  Badge,
  Button,
  Card,
  CardContent,
  Input,
  PageLoader,
  Select,
} from '../../shared/components/ui'
import {
  APPLICABLE_GENDERS,
  APPLICABLE_GENDER_LABELS,
  EXAM_PURPOSE_LABELS,
  EXAM_PURPOSE_TYPES,
} from '../../shared/constants/domain'
import { formatCurrencyVnd } from '../../shared/utils/format'
import { ServicePackageFormModal } from './components/ServicePackageFormModal'
import { useServicePackagesQuery } from './hooks'
import { computeSavingsInfo } from './schemas'

export function ServicePackagesPage() {
  const { isAdmin } = useAuth()

  const [purposeFilter, setPurposeFilter] = useState('')
  const [genderFilter, setGenderFilter] = useState('')
  const [activeFilter, setActiveFilter] = useState<'all' | 'active'>('all')
  const [search, setSearch] = useState('')
  const [isCreateOpen, setIsCreateOpen] = useState(false)

  const packagesQuery = useServicePackagesQuery({
    purposeType: purposeFilter || undefined,
    gender: genderFilter || undefined,
    activeOnly: activeFilter === 'active' ? true : undefined,
  })

  const displayedPackages = useMemo(() => {
    const list = packagesQuery.data ?? []
    const kw = search.trim().toLowerCase()
    if (!kw) {
      return list
    }
    return list.filter(
      (pkg) =>
        pkg.packageCode.toLowerCase().includes(kw) ||
        pkg.packageName.toLowerCase().includes(kw) ||
        (pkg.templateFormCode?.toLowerCase().includes(kw) ?? false),
    )
  }, [packagesQuery.data, search])

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <div className="flex items-center gap-2">
            <h1 className="text-lg font-bold text-slate-900">
              Quản lý Gói khám Dịch vụ
            </h1>
            {!isAdmin && <Badge variant="retired">Chế độ tra cứu</Badge>}
          </div>
          <p className="text-xs text-slate-500">
            Cấu hình gói KSK Đi học / Đi làm, Định kỳ và đối chiếu trực quan Giá gói (basePrice) với
            Tổng giá lẻ (totalRetailPrice).
          </p>
        </div>

        {isAdmin && (
          <Button
            variant="primary"
            leftIcon={<Plus className="h-4 w-4" />}
            onClick={() => setIsCreateOpen(true)}
          >
            Tạo gói khám mới
          </Button>
        )}
      </div>

      {/* Filter Bar */}
      <Card>
        <CardContent className="grid grid-cols-1 gap-3 p-4 sm:grid-cols-2 lg:grid-cols-4">
          <Input
            placeholder="Tìm mã hoặc tên gói khám..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            leftElement={<Search className="h-4 w-4" />}
          />

          <Select
            aria-label="Lọc mục đích khám"
            value={purposeFilter}
            onChange={(e) => setPurposeFilter(e.target.value)}
            options={[
              { value: '', label: 'Tất cả mục đích khám' },
              ...EXAM_PURPOSE_TYPES.map((p) => ({
                value: p,
                label: EXAM_PURPOSE_LABELS[p],
              })),
            ]}
          />

          <Select
            aria-label="Lọc giới tính áp dụng"
            value={genderFilter}
            onChange={(e) => setGenderFilter(e.target.value)}
            options={[
              { value: '', label: 'Mọi giới tính' },
              ...APPLICABLE_GENDERS.map((g) => ({
                value: g,
                label: APPLICABLE_GENDER_LABELS[g],
              })),
            ]}
          />

          <Select
            aria-label="Lọc trạng thái gói"
            value={activeFilter}
            onChange={(e) => setActiveFilter(e.target.value as 'all' | 'active')}
            options={[
              { value: 'all', label: 'Mọi trạng thái' },
              { value: 'active', label: 'Đang mở bán' },
            ]}
          />
        </CardContent>
      </Card>

      {/* Packages Grid */}
      {packagesQuery.isLoading ? (
        <PageLoader message="Đang tải danh sách gói khám dịch vụ..." />
      ) : packagesQuery.isError ? (
        <Alert
          variant="error"
          title="Không tải được danh sách gói khám"
          action={
            <Button
              variant="outline"
              size="xs"
              onClick={() => void packagesQuery.refetch()}
            >
              Thử tải lại
            </Button>
          }
        >
          {extractApiErrorMessage(packagesQuery.error)}
        </Alert>
      ) : displayedPackages.length === 0 ? (
        <Card>
          <CardContent className="flex flex-col items-center gap-2 py-12 text-center">
            <Package className="h-8 w-8 text-slate-400" />
            <p className="text-sm font-semibold text-slate-700">
              Không tìm thấy gói khám dịch vụ phù hợp
            </p>
            <p className="text-xs text-slate-500">
              Thử thay đổi bộ lọc mục đích khám, giới tính hoặc từ khóa tìm kiếm.
            </p>
          </CardContent>
        </Card>
      ) : (
        <div className="grid grid-cols-1 gap-4 md:grid-cols-2 xl:grid-cols-3">
          {displayedPackages.map((pkg) => {
            const clinicalCount = pkg.items.filter(
              (i) => i.itemType === 'CLINICAL_SPECIALTY',
            ).length
            const diagnosticCount = pkg.items.filter(
              (i) => i.itemType === 'DIAGNOSTIC_SERVICE',
            ).length
            const { diff, percent } = computeSavingsInfo(
              pkg.basePrice,
              pkg.totalRetailPrice,
            )

            return (
              <Card
                key={pkg.id}
                className="flex flex-col justify-between transition-all hover:border-teal-600/50 hover:shadow-sm"
              >
                <div className="p-5 space-y-4">
                  {/* Top badges */}
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <span className="font-mono text-xs font-bold text-teal-800">
                      {pkg.packageCode}
                    </span>
                    <div className="flex items-center gap-1.5">
                      <Badge
                        variant={
                          pkg.applicableGender === 'FEMALE'
                            ? 'purple'
                            : pkg.applicableGender === 'MALE'
                              ? 'info'
                              : 'retired'
                        }
                      >
                        {APPLICABLE_GENDER_LABELS[pkg.applicableGender]}
                      </Badge>
                      <Badge variant={pkg.isActive ? 'active' : 'retired'}>
                        {pkg.isActive ? 'Đang mở bán' : 'Tạm ngưng'}
                      </Badge>
                    </div>
                  </div>

                  {/* Title & template */}
                  <div>
                    <h2 className="text-base font-bold text-slate-900">
                      {pkg.packageName}
                    </h2>
                    <p className="mt-1 text-xs text-slate-500">
                      Mục đích:{' '}
                      <span className="font-medium text-slate-700">
                        {EXAM_PURPOSE_LABELS[pkg.purposeType] ?? pkg.purposeType}
                      </span>
                    </p>
                    {pkg.templateFormCode && (
                      <p className="mt-0.5 text-xs text-slate-500">
                        Biểu mẫu:{' '}
                        <span className="font-mono font-medium text-slate-700">
                          {pkg.templateFormCode} v{pkg.templateVersionNo}
                        </span>
                      </p>
                    )}
                  </div>

                  {/* Financial comparison box */}
                  <div className="rounded-xl border border-slate-200 bg-slate-50/80 p-3.5 space-y-2">
                    <div className="flex items-baseline justify-between gap-2">
                      <span className="text-xs font-medium text-slate-600">
                        Giá trọn gói:
                      </span>
                      <span className="text-lg font-extrabold text-teal-800">
                        {formatCurrencyVnd(pkg.basePrice)}
                      </span>
                    </div>

                    <div className="flex items-center justify-between text-xs">
                      <span className="text-slate-500">Tổng giá lẻ cấu thành:</span>
                      <span
                        className={
                          diff > 0
                            ? 'font-medium text-slate-500 line-through'
                            : 'font-medium text-slate-700'
                        }
                      >
                        {formatCurrencyVnd(pkg.totalRetailPrice)}
                      </span>
                    </div>

                    <div className="border-t border-slate-200/80 pt-2 flex items-center justify-between text-xs">
                      <span className="text-slate-500">Chênh lệch gói:</span>
                      {pkg.totalRetailPrice === 0 ? (
                        <span className="text-slate-400">Chưa có hạng mục</span>
                      ) : diff > 0 ? (
                        <Badge variant="active">
                          <TrendingDown className="h-3 w-3" />
                          Tiết kiệm {formatCurrencyVnd(diff)} (-{percent}%)
                        </Badge>
                      ) : diff === 0 ? (
                        <Badge variant="retired">Bằng tổng giá lẻ</Badge>
                      ) : (
                        <Badge variant="draft">
                          +{formatCurrencyVnd(Math.abs(diff))} so với giá lẻ
                        </Badge>
                      )}
                    </div>
                  </div>

                  {/* Item counts */}
                  <div className="flex items-center gap-3 text-xs text-slate-600">
                    <span className="inline-flex items-center gap-1 font-medium">
                      <Stethoscope className="h-3.5 w-3.5 text-teal-700" />
                      {clinicalCount} chuyên khoa
                    </span>
                    <span>•</span>
                    <span className="inline-flex items-center gap-1 font-medium">
                      <FlaskConical className="h-3.5 w-3.5 text-indigo-600" />
                      {diagnosticCount} dịch vụ CLS
                    </span>
                  </div>
                </div>

                <div className="border-t border-slate-100 bg-slate-50/60 px-5 py-3 rounded-b-xl flex justify-end">
                  <Link
                    to={`/catalog/service-packages/${pkg.id}`}
                    className="inline-flex items-center gap-1.5 text-xs font-semibold text-teal-700 hover:text-teal-900"
                  >
                    {isAdmin ? 'Chi tiết & Cấu hình hạng mục' : 'Xem chi tiết hạng mục'}
                    <ArrowRight className="h-3.5 w-3.5" />
                  </Link>
                </div>
              </Card>
            )
          })}
        </div>
      )}

      {isAdmin && (
        <ServicePackageFormModal
          isOpen={isCreateOpen}
          onClose={() => setIsCreateOpen(false)}
          editingPackage={null}
        />
      )}
    </div>
  )
}

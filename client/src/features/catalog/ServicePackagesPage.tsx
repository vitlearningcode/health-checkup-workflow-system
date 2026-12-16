import {
  ArrowRight,
  Plus,
  Search,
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

  const allLoaded = useMemo(() => packagesQuery.data ?? [], [packagesQuery.data])

  const displayedPackages = useMemo(() => {
    const kw = search.trim().toLowerCase()
    if (!kw) {
      return allLoaded
    }
    return allLoaded.filter(
      (pkg) =>
        pkg.packageCode.toLowerCase().includes(kw) ||
        pkg.packageName.toLowerCase().includes(kw) ||
        (pkg.templateFormCode?.toLowerCase().includes(kw) ?? false),
    )
  }, [allLoaded, search])

  const summary = useMemo(() => {
    const activeCount = displayedPackages.filter((p) => p.isActive).length
    const totalItems = displayedPackages.reduce((acc, p) => acc + p.items.length, 0)
    return { activeCount, totalItems }
  }, [displayedPackages])

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <span className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            DANH MỤC &amp; ĐỊNH GIÁ
          </span>
          <h1 className="mt-1 text-xl font-bold tracking-tight text-slate-900">
            Gói khám Dịch vụ
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            Cấu hình gói KSK Đi học / Đi làm, Định kỳ và đối chiếu giá trọn gói với tổng giá lẻ cấu
            thành.
          </p>
        </div>

        {isAdmin && (
          <Button
            variant="primary"
            size="sm"
            leftIcon={<Plus className="h-3.5 w-3.5" />}
            onClick={() => setIsCreateOpen(true)}
          >
            Tạo gói khám mới
          </Button>
        )}
      </div>

      {/* Unified Summary Strip */}
      <div className="grid grid-cols-1 divide-y divide-slate-200 rounded-md border border-[#E2E8F0] bg-white sm:grid-cols-3 sm:divide-x sm:divide-y-0">
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Gói khám hiển thị</p>
          <p className="mt-1 text-[15px] font-semibold text-slate-900 tabular-nums">
            {displayedPackages.length} gói khám
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Trạng thái mở bán</p>
          <p className="mt-1 text-[15px] font-semibold text-emerald-700 tabular-nums">
            {summary.activeCount} đang mở bán
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Tổng hạng mục cấu thành</p>
          <p className="mt-1 text-[15px] font-semibold text-slate-900 tabular-nums">
            {summary.totalItems} hạng mục chuyên khoa &amp; CLS
          </p>
        </div>
      </div>

      {/* Filter Toolbar */}
      <div className="grid grid-cols-1 gap-2.5 rounded-md border border-[#E2E8F0] bg-white p-3 sm:grid-cols-2 lg:grid-cols-4">
        <Input
          placeholder="Tìm mã hoặc tên gói khám..."
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          leftElement={<Search className="h-3.5 w-3.5" />}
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
          aria-label="Xem trước theo giới tính người khám"
          value={genderFilter}
          onChange={(e) => setGenderFilter(e.target.value)}
          options={[
            { value: '', label: 'Xem trước theo người khám: Tất cả' },
            ...APPLICABLE_GENDERS.map((g) => ({
              value: g,
              label:
                g === 'ALL'
                  ? 'Gói chung: Cả hai giới'
                  : g === 'MALE'
                    ? 'Người khám: Nam'
                    : 'Người khám: Nữ',
            })),
          ]}
        />

        <Select
          aria-label="Lọc trạng thái gói"
          value={activeFilter}
          onChange={(e) => setActiveFilter(e.target.value as 'all' | 'active')}
          options={[
            { value: 'all', label: 'Tất cả trạng thái' },
            { value: 'active', label: 'Đang mở bán' },
          ]}
        />
      </div>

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
          <CardContent className="py-10 text-center">
            <p className="text-[13px] font-semibold text-slate-700">
              Không tìm thấy gói khám dịch vụ phù hợp
            </p>
            <p className="mt-1 text-xs text-slate-500">
              Thử thay đổi bộ lọc mục đích khám, giới tính hoặc từ khóa tìm kiếm.
            </p>
          </CardContent>
        </Card>
      ) : (
        <div className="grid grid-cols-1 gap-3.5 md:grid-cols-2 xl:grid-cols-3">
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
                className="flex flex-col justify-between transition-colors hover:border-[#0F766E]"
              >
                <div className="p-4 space-y-3.5">
                  {/* Code & semantic status */}
                  <div className="flex items-center justify-between gap-2">
                    <span className="font-mono text-xs font-semibold text-slate-900">
                      {pkg.packageCode}
                    </span>
                    <Badge variant={pkg.isActive ? 'active' : 'retired'} withDot>
                      {pkg.isActive ? 'Đang mở bán' : 'Tạm ngưng'}
                    </Badge>
                  </div>

                  {/* Title & plain metadata */}
                  <div>
                    <h2 className="line-clamp-1 text-[15px] font-bold text-slate-900" title={pkg.packageName}>
                      {pkg.packageName}
                    </h2>
                    <p className="mt-1 text-xs text-slate-500">
                      <span>{EXAM_PURPOSE_LABELS[pkg.purposeType] ?? pkg.purposeType}</span>
                      <span className="mx-1.5 text-slate-300">·</span>
                      <span className="font-medium text-slate-700">
                        {APPLICABLE_GENDER_LABELS[pkg.applicableGender]}
                      </span>
                    </p>
                    {pkg.templateFormCode && (
                      <p className="mt-0.5 font-mono text-[11.5px] text-slate-400">
                        {pkg.templateFormCode} · v{pkg.templateVersionNo}
                      </p>
                    )}
                  </div>

                  {/* Financial comparison strip */}
                  <div className="divide-y divide-slate-200 rounded-md border border-[#E2E8F0] bg-[#FAFBFC] text-xs">
                    <div className="flex items-baseline justify-between px-3 py-2">
                      <span className="text-slate-500">Giá trọn gói</span>
                      <span className="font-mono text-[15px] font-semibold text-[#0F766E] tabular-nums">
                        {formatCurrencyVnd(pkg.basePrice)}
                      </span>
                    </div>
                    <div className="flex items-center justify-between px-3 py-2">
                      <span className="text-slate-500">Tổng giá lẻ</span>
                      <span
                        className={
                          diff > 0
                            ? 'font-mono text-slate-400 line-through tabular-nums'
                            : 'font-mono font-medium text-slate-700 tabular-nums'
                        }
                      >
                        {formatCurrencyVnd(pkg.totalRetailPrice)}
                      </span>
                    </div>
                    <div className="flex items-center justify-between px-3 py-2">
                      <span className="text-slate-500">Chênh lệch</span>
                      {pkg.totalRetailPrice === 0 ? (
                        <span className="text-slate-400">Chưa cấu hình hạng mục</span>
                      ) : diff > 0 ? (
                        <span className="font-mono font-medium text-emerald-700 tabular-nums">
                          -{formatCurrencyVnd(diff)} (-{percent}%)
                        </span>
                      ) : diff === 0 ? (
                        <span className="font-mono text-slate-600 tabular-nums">0 đ</span>
                      ) : (
                        <span className="font-mono font-medium text-amber-700 tabular-nums">
                          +{formatCurrencyVnd(Math.abs(diff))}
                        </span>
                      )}
                    </div>
                  </div>
                </div>

                <div className="flex items-center justify-between rounded-b-md border-t border-[#E2E8F0] bg-[#FAFBFC] px-4 py-2.5 text-xs">
                  <span className="text-slate-500 tabular-nums">
                    {clinicalCount} khoa lá · {diagnosticCount} CLS
                  </span>
                  <Link
                    to={`/catalog/service-packages/${pkg.id}`}
                    className="inline-flex items-center gap-1 font-semibold text-[#0F766E] hover:underline"
                  >
                    {isAdmin ? 'Cấu hình hạng mục' : 'Xem hạng mục'}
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

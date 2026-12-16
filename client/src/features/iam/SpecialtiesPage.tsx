import {
  ChevronDown,
  ChevronRight,
  Coins,
  Edit3,
  Plus,
  Search,
} from 'lucide-react'
import { Fragment, useMemo, useState } from 'react'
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
import { formatCurrencyVnd } from '../../shared/utils/format'
import { SpecialtyFormModal } from './components/SpecialtyFormModal'
import { SpecialtyPriceModal } from './components/SpecialtyPriceModal'
import { useSpecialtiesQuery } from './hooks'
import type { SpecialtyDto } from './types'

export function SpecialtiesPage() {
  const { isAdmin } = useAuth()

  const [search, setSearch] = useState('')
  const [activeFilter, setActiveFilter] = useState<'all' | 'active'>('all')
  const [collapsedParents, setCollapsedParents] = useState<Record<string, boolean>>({})

  const [isFormOpen, setIsFormOpen] = useState(false)
  const [editingSpecialty, setEditingSpecialty] = useState<SpecialtyDto | null>(null)
  const [defaultParentId, setDefaultParentId] = useState<string | null>(null)
  const [pricingSpecialty, setPricingSpecialty] = useState<SpecialtyDto | null>(null)

  const treeQuery = useSpecialtiesQuery({
    tree: true,
    activeOnly: activeFilter === 'active' ? true : undefined,
  })

  const parentCandidates = useMemo(
    () => (treeQuery.data ?? []).filter((root) => !root.isLeaf),
    [treeQuery.data],
  )

  const filteredRoots = useMemo(() => {
    const roots = treeQuery.data ?? []
    const keyword = search.trim().toLowerCase()
    if (!keyword) {
      return roots
    }

    return roots
      .map((root) => {
        const rootMatch =
          root.code.toLowerCase().includes(keyword) ||
          root.name.toLowerCase().includes(keyword)
        const matchingChildren = root.children.filter(
          (child) =>
            child.code.toLowerCase().includes(keyword) ||
            child.name.toLowerCase().includes(keyword),
        )

        if (rootMatch) {
          return root
        }
        if (matchingChildren.length > 0) {
          return { ...root, children: matchingChildren }
        }
        return null
      })
      .filter((item): item is SpecialtyDto => item !== null)
  }, [treeQuery.data, search])

  const stats = useMemo(() => {
    const roots = treeQuery.data ?? []
    let leafCount = 0
    let parentCount = 0
    let standaloneCount = 0
    for (const r of roots) {
      if (r.isLeaf) {
        leafCount += 1
        standaloneCount += 1
      } else {
        parentCount += 1
        leafCount += r.children.length
      }
    }
    return { parentCount, leafCount, standaloneCount, totalNodes: parentCount + leafCount }
  }, [treeQuery.data])

  const visibleRowCount = useMemo(() => {
    let count = 0
    for (const root of filteredRoots) {
      count += 1
      const isCollapsed = Boolean(collapsedParents[root.id]) && search.trim() === ''
      if (!root.isLeaf && !isCollapsed) {
        count += root.children.length
      }
    }
    return count
  }, [filteredRoots, collapsedParents, search])

  const toggleParentCollapse = (parentId: string) => {
    setCollapsedParents((prev) => ({
      ...prev,
      [parentId]: !prev[parentId],
    }))
  }

  const openCreateRoot = () => {
    setEditingSpecialty(null)
    setDefaultParentId(null)
    setIsFormOpen(true)
  }

  const openCreateChild = (parentId: string) => {
    setEditingSpecialty(null)
    setDefaultParentId(parentId)
    setIsFormOpen(true)
  }

  const openEdit = (spec: SpecialtyDto) => {
    setEditingSpecialty(spec)
    setDefaultParentId(null)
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
            Chuyên khoa 2 tầng &amp; Định giá Khám lẻ
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            Cấu trúc cây 2 tầng theo Mẫu số 03 Phụ lục XXIV (Nhóm Nội khoa 8 mục a–h &amp; các chuyên
            khoa độc lập).
          </p>
        </div>

        {isAdmin && (
          <Button
            variant="primary"
            size="sm"
            leftIcon={<Plus className="h-3.5 w-3.5" />}
            onClick={openCreateRoot}
          >
            Thêm chuyên khoa
          </Button>
        )}
      </div>

      {/* Unified Summary Strip */}
      <div className="grid grid-cols-1 divide-y divide-slate-200 rounded-md border border-[#E2E8F0] bg-white sm:grid-cols-3 sm:divide-x sm:divide-y-0">
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Nhóm chuyên khoa cha (Tầng 1)</p>
          <p className="mt-1 text-[15px] font-semibold text-slate-900 tabular-nums">
            {stats.parentCount} nhóm cha
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Chuyên khoa lá trực tiếp khám</p>
          <p className="mt-1 text-[15px] font-semibold text-slate-900 tabular-nums">
            {stats.leafCount} khoa lá
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Chuyên khoa độc lập</p>
          <p className="mt-1 text-[15px] font-semibold text-slate-900 tabular-nums">
            {stats.standaloneCount} khoa
          </p>
        </div>
      </div>

      <Card>
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-[#E2E8F0] px-4 py-3">
          <h2 className="text-[15px] font-bold tracking-tight text-slate-900">
            Cây danh mục chuyên khoa lâm sàng
          </h2>
          <span className="font-mono text-[11.5px] text-slate-400">
            2-LEVEL HIERARCHY
          </span>
        </div>

        <div className="flex flex-wrap items-center justify-between gap-2.5 border-b border-[#E2E8F0] bg-white px-4 py-2.5">
          <div className="flex flex-1 flex-wrap items-center gap-2.5">
            <div className="w-full sm:w-72">
              <Input
                placeholder="Tìm mã hoặc tên chuyên khoa..."
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                leftElement={<Search className="h-3.5 w-3.5" />}
              />
            </div>
            <div className="w-full sm:w-48">
              <Select
                aria-label="Lọc trạng thái chuyên khoa"
                value={activeFilter}
                onChange={(e) => setActiveFilter(e.target.value as 'all' | 'active')}
                options={[
                  { value: 'all', label: 'Tất cả trạng thái' },
                  { value: 'active', label: 'Đang áp dụng' },
                ]}
              />
            </div>
          </div>

          <span className="font-mono text-xs text-slate-500 tabular-nums">
            {visibleRowCount} dòng hiển thị
          </span>
        </div>

        <CardContent className="p-0">
          {treeQuery.isLoading ? (
            <div className="p-6">
              <PageLoader message="Đang tải cây danh mục chuyên khoa..." />
            </div>
          ) : treeQuery.isError ? (
            <div className="p-4">
              <Alert
                variant="error"
                title="Không tải được danh mục chuyên khoa"
                action={
                  <Button
                    variant="outline"
                    size="xs"
                    onClick={() => void treeQuery.refetch()}
                  >
                    Thử tải lại
                  </Button>
                }
              >
                {extractApiErrorMessage(treeQuery.error)}
              </Alert>
            </div>
          ) : (
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead className="w-12">TT</TableHead>
                  <TableHead>TÊN CHUYÊN KHOA (CẤU TRÚC 2 TẦNG)</TableHead>
                  <TableHead className="w-40">MÃ CK</TableHead>
                  <TableHead className="w-52">PHÂN CẤP</TableHead>
                  <TableHead className="text-right">ĐƠN GIÁ KHÁM LẺ</TableHead>
                  <TableHead>TRẠNG THÁI</TableHead>
                  {isAdmin && <TableHead className="text-right">THAO TÁC</TableHead>}
                </TableRow>
              </TableHeader>
              <TableBody>
                {filteredRoots.length === 0 ? (
                  <EmptyTableState
                    colSpan={isAdmin ? 7 : 6}
                    title="Không tìm thấy chuyên khoa phù hợp"
                    description="Thử xóa bộ lọc tìm kiếm để xem toàn bộ cây chuyên khoa."
                  />
                ) : (
                  filteredRoots.map((root) => {
                    const isParent = !root.isLeaf
                    const isCollapsed = Boolean(collapsedParents[root.id]) && search.trim() === ''

                    return (
                      <Fragment key={root.id}>
                        <TableRow className={isParent ? 'bg-[#F8FAFC]' : ''}>
                          <TableCell className="font-mono text-xs text-slate-400 tabular-nums">
                            {String(root.displayOrder).padStart(2, '0')}
                          </TableCell>
                          <TableCell>
                            {isParent ? (
                              <button
                                type="button"
                                onClick={() => toggleParentCollapse(root.id)}
                                className="inline-flex items-center gap-1.5 text-left font-semibold text-slate-900 hover:text-[#0F766E]"
                              >
                                {isCollapsed ? (
                                  <ChevronRight className="h-4 w-4 text-slate-500" />
                                ) : (
                                  <ChevronDown className="h-4 w-4 text-slate-500" />
                                )}
                                <span>{root.name}</span>
                              </button>
                            ) : (
                              <span className="font-medium text-slate-900">{root.name}</span>
                            )}
                          </TableCell>
                          <TableCell className="font-mono text-xs font-medium text-slate-800">
                            {root.code}
                          </TableCell>
                          <TableCell className="text-[12.5px] text-slate-600">
                            {isParent
                              ? `Nhóm khoa cha · ${root.children.length} khoa lá`
                              : 'Chuyên khoa độc lập'}
                          </TableCell>
                          <TableCell className="text-right">
                            {isParent ? (
                              <span className="text-xs text-slate-400">—</span>
                            ) : (
                              <span className="font-mono text-xs font-semibold text-slate-900 tabular-nums">
                                {formatCurrencyVnd(root.defaultPrice)}
                              </span>
                            )}
                          </TableCell>
                          <TableCell>
                            <Badge variant={root.isActive ? 'active' : 'retired'} withDot>
                              {root.isActive ? 'Đang áp dụng' : 'Ngừng áp dụng'}
                            </Badge>
                          </TableCell>
                          {isAdmin && (
                            <TableCell className="text-right whitespace-nowrap">
                              <div className="inline-flex items-center gap-1.5">
                                {isParent ? (
                                  <Button
                                    variant="secondary"
                                    size="xs"
                                    leftIcon={<Plus className="h-3.5 w-3.5" />}
                                    onClick={() => openCreateChild(root.id)}
                                  >
                                    Thêm mục con
                                  </Button>
                                ) : (
                                  <Button
                                    variant="secondary"
                                    size="xs"
                                    leftIcon={<Coins className="h-3.5 w-3.5" />}
                                    onClick={() => setPricingSpecialty(root)}
                                  >
                                    Đổi giá lẻ
                                  </Button>
                                )}
                                <Button
                                  variant="outline"
                                  size="xs"
                                  leftIcon={<Edit3 className="h-3.5 w-3.5" />}
                                  onClick={() => openEdit(root)}
                                >
                                  Sửa
                                </Button>
                              </div>
                            </TableCell>
                          )}
                        </TableRow>

                        {/* Render 2nd-level leaf children */}
                        {isParent &&
                          !isCollapsed &&
                          root.children.map((child, idx) => {
                            const isLast = idx === root.children.length - 1
                            return (
                              <TableRow key={child.id}>
                                <TableCell className="font-mono text-xs text-slate-400 tabular-nums">
                                  {String(child.displayOrder).padStart(2, '0')}
                                </TableCell>
                                <TableCell className="pl-8">
                                  <div className="flex items-center gap-2">
                                    <span
                                      aria-hidden="true"
                                      className="font-mono text-xs text-slate-300 select-none"
                                    >
                                      {isLast ? '└─' : '├─'}
                                    </span>
                                    <span className="font-medium text-slate-800">
                                      {child.name}
                                    </span>
                                  </div>
                                </TableCell>
                                <TableCell className="font-mono text-xs text-slate-600">
                                  {child.code}
                                </TableCell>
                                <TableCell className="text-[12.5px] text-slate-500">
                                  Khoa lá · <span className="font-mono">{root.code}</span>
                                </TableCell>
                                <TableCell className="text-right font-mono text-xs font-semibold text-slate-900 tabular-nums">
                                  {formatCurrencyVnd(child.defaultPrice)}
                                </TableCell>
                                <TableCell>
                                  <Badge variant={child.isActive ? 'active' : 'retired'} withDot>
                                    {child.isActive ? 'Đang áp dụng' : 'Ngừng áp dụng'}
                                  </Badge>
                                </TableCell>
                                {isAdmin && (
                                  <TableCell className="text-right whitespace-nowrap">
                                    <div className="inline-flex items-center gap-1.5">
                                      <Button
                                        variant="secondary"
                                        size="xs"
                                        leftIcon={<Coins className="h-3.5 w-3.5" />}
                                        onClick={() => setPricingSpecialty(child)}
                                      >
                                        Đổi giá lẻ
                                      </Button>
                                      <Button
                                        variant="outline"
                                        size="xs"
                                        leftIcon={<Edit3 className="h-3.5 w-3.5" />}
                                        onClick={() => openEdit(child)}
                                      >
                                        Sửa
                                      </Button>
                                    </div>
                                  </TableCell>
                                )}
                              </TableRow>
                            )
                          })}
                      </Fragment>
                    )
                  })
                )}
              </TableBody>
            </Table>
          )}
        </CardContent>

        <div className="flex items-center justify-between rounded-b-md border-t border-[#E2E8F0] bg-[#FAFBFC] px-4 py-2.5 text-xs text-slate-500">
          <span className="tabular-nums">
            Hiển thị <strong className="font-semibold text-slate-700">{visibleRowCount}</strong>{' '}
            / <strong className="font-semibold text-slate-700">{stats.totalNodes}</strong> mục chuyên khoa
          </span>
          <span className="font-mono text-[11.5px] text-slate-400">
            MỤC II · MẪU SỐ 03
          </span>
        </div>
      </Card>

      {isAdmin && (
        <>
          <SpecialtyFormModal
            isOpen={isFormOpen}
            onClose={() => setIsFormOpen(false)}
            editingSpecialty={editingSpecialty}
            defaultParentId={defaultParentId}
            parentCandidates={parentCandidates}
          />

          <SpecialtyPriceModal
            specialty={pricingSpecialty}
            onClose={() => setPricingSpecialty(null)}
          />
        </>
      )}
    </div>
  )
}

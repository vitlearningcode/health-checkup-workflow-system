import {
  ChevronDown,
  ChevronRight,
  Coins,
  Edit3,
  FolderTree,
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
    for (const r of roots) {
      if (r.isLeaf) {
        leafCount += 1
      } else {
        parentCount += 1
        leafCount += r.children.length
      }
    }
    return { parentCount, leafCount }
  }, [treeQuery.data])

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
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <div className="flex items-center gap-2">
            <h1 className="text-lg font-bold text-slate-900">
              Chuyên khoa 2 tầng &amp; Định giá Khám lẻ
            </h1>
            {!isAdmin && <Badge variant="retired">Chế độ tra cứu</Badge>}
          </div>
          <p className="text-xs text-slate-500">
            Cấu trúc cây 2 tầng theo Mẫu số 03 Phụ lục XXIV (Nhóm Nội khoa 8 mục a–h &amp; các chuyên
            khoa độc lập).
          </p>
        </div>

        {isAdmin && (
          <Button
            variant="primary"
            leftIcon={<Plus className="h-4 w-4" />}
            onClick={openCreateRoot}
          >
            Thêm chuyên khoa
          </Button>
        )}
      </div>

      <Card>
        <CardHeader className="bg-slate-50/50">
          <div>
            <CardTitle>Cây danh mục chuyên khoa lâm sàng</CardTitle>
            <CardDescription>
              Gồm {stats.parentCount} nhóm chuyên khoa cha và {stats.leafCount} chuyên khoa lá trực
              tiếp khám
            </CardDescription>
          </div>

          <div className="flex w-full flex-col gap-2.5 sm:w-auto sm:flex-row sm:items-center">
            <div className="w-full sm:w-64">
              <Input
                placeholder="Tìm mã hoặc tên chuyên khoa..."
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                leftElement={<Search className="h-4 w-4" />}
              />
            </div>
            <div className="w-full sm:w-44">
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
        </CardHeader>

        <CardContent className="p-0">
          {treeQuery.isLoading ? (
            <div className="p-6">
              <PageLoader message="Đang tải cây danh mục chuyên khoa..." />
            </div>
          ) : treeQuery.isError ? (
            <div className="p-5">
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
                  <TableHead>Tên chuyên khoa (Cấu trúc 2 tầng)</TableHead>
                  <TableHead>Mã CK</TableHead>
                  <TableHead>Phân cấp</TableHead>
                  <TableHead className="text-right">Đơn giá khám lẻ</TableHead>
                  <TableHead className="text-center">Thứ tự</TableHead>
                  <TableHead>Trạng thái</TableHead>
                  {isAdmin && <TableHead className="text-right">Thao tác</TableHead>}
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
                        <TableRow className={isParent ? 'bg-teal-50/35 hover:bg-teal-50/60' : ''}>
                          <TableCell>
                            {isParent ? (
                              <button
                                type="button"
                                onClick={() => toggleParentCollapse(root.id)}
                                className="inline-flex items-center gap-2 text-left font-semibold text-teal-950 hover:text-teal-800"
                              >
                                {isCollapsed ? (
                                  <ChevronRight className="h-4 w-4 text-teal-700" />
                                ) : (
                                  <ChevronDown className="h-4 w-4 text-teal-700" />
                                )}
                                <FolderTree className="h-4 w-4 text-teal-700" />
                                <span>{root.name}</span>
                              </button>
                            ) : (
                              <span className="font-semibold text-slate-900">{root.name}</span>
                            )}
                          </TableCell>
                          <TableCell className="font-mono text-xs font-semibold text-slate-700">
                            {root.code}
                          </TableCell>
                          <TableCell>
                            {isParent ? (
                              <Badge variant="teal">
                                Nhóm khoa cha ({root.children.length} mục con)
                              </Badge>
                            ) : (
                              <Badge variant="info">Chuyên khoa độc lập</Badge>
                            )}
                          </TableCell>
                          <TableCell className="text-right font-semibold">
                            {isParent ? (
                              <span className="text-xs font-normal text-slate-400">
                                Không khám lẻ (Nhóm cha)
                              </span>
                            ) : (
                              <span className="text-slate-900">
                                {formatCurrencyVnd(root.defaultPrice)}
                              </span>
                            )}
                          </TableCell>
                          <TableCell className="text-center text-xs text-slate-500">
                            #{root.displayOrder}
                          </TableCell>
                          <TableCell>
                            <Badge variant={root.isActive ? 'active' : 'retired'}>
                              {root.isActive ? 'Đang áp dụng' : 'Ngừng áp dụng'}
                            </Badge>
                          </TableCell>
                          {isAdmin && (
                            <TableCell className="text-right">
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
                              <TableRow key={child.id} className="bg-white">
                                <TableCell className="pl-10">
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
                                <TableCell>
                                  <Badge variant="retired">Mục con {root.code}</Badge>
                                </TableCell>
                                <TableCell className="text-right font-semibold text-slate-900">
                                  {formatCurrencyVnd(child.defaultPrice)}
                                </TableCell>
                                <TableCell className="text-center text-xs text-slate-500">
                                  #{child.displayOrder}
                                </TableCell>
                                <TableCell>
                                  <Badge variant={child.isActive ? 'active' : 'retired'}>
                                    {child.isActive ? 'Đang áp dụng' : 'Ngừng áp dụng'}
                                  </Badge>
                                </TableCell>
                                {isAdmin && (
                                  <TableCell className="text-right">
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

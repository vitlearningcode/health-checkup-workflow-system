import {
  CheckCircle2,
  Copy,
  Eye,
  Plus,
  Search,
} from 'lucide-react'
import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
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
  Input,
  PageLoader,
  Select,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
  useToast,
  type BadgeVariant,
} from '../../shared/components/ui'
import {
  CONCLUSION_MODE_LABELS,
  TEMPLATE_STATUSES,
  TEMPLATE_STATUS_LABELS,
  type TemplateStatus,
} from '../../shared/constants/domain'
import { formatDate } from '../../shared/utils/format'
import { CreateTemplateModal } from './components/CreateTemplateModal'
import {
  useActivateTemplateMutation,
  useCloneTemplateMutation,
  useTemplatesQuery,
} from './hooks'
import type { ExamTemplateSummaryDto } from './types'

const statusVariantMap: Record<TemplateStatus, BadgeVariant> = {
  DRAFT: 'draft',
  ACTIVE: 'active',
  RETIRED: 'retired',
}

export function TemplatesPage() {
  const { isAdmin } = useAuth()
  const navigate = useNavigate()
  const toast = useToast()

  const [statusFilter, setStatusFilter] = useState<string>('')
  const [search, setSearch] = useState('')
  const [isCreateOpen, setIsCreateOpen] = useState(false)
  const [cloningTemplate, setCloningTemplate] = useState<ExamTemplateSummaryDto | null>(null)
  const [activatingTemplate, setActivatingTemplate] =
    useState<ExamTemplateSummaryDto | null>(null)

  const templatesQuery = useTemplatesQuery()
  const cloneMutation = useCloneTemplateMutation()
  const activateMutation = useActivateTemplateMutation()

  const allTemplates = useMemo(() => templatesQuery.data ?? [], [templatesQuery.data])

  const counts = useMemo(() => {
    let active = 0
    let draft = 0
    let retired = 0
    for (const t of allTemplates) {
      if (t.status === 'ACTIVE') active += 1
      else if (t.status === 'DRAFT') draft += 1
      else retired += 1
    }
    return { total: allTemplates.length, active, draft, retired }
  }, [allTemplates])

  const displayedTemplates = useMemo(() => {
    const kw = search.trim().toLowerCase()
    return allTemplates.filter((t) => {
      if (statusFilter && t.status !== statusFilter) {
        return false
      }
      if (!kw) {
        return true
      }
      return (
        t.formCode.toLowerCase().includes(kw) ||
        t.title.toLowerCase().includes(kw) ||
        t.legalBasis.toLowerCase().includes(kw)
      )
    })
  }, [allTemplates, statusFilter, search])

  const handleConfirmClone = async () => {
    if (!cloningTemplate) {
      return
    }
    try {
      const cloned = await cloneMutation.mutateAsync(cloningTemplate.id)
      toast.success(
        `Đã nhân bản sang phiên bản v${cloned.versionNo} (Bản nháp) gồm ${cloned.parameters.length} chỉ tiêu.`,
      )
      setCloningTemplate(null)
      navigate(`/catalog/templates/${cloned.id}`)
    } catch (err: unknown) {
      toast.error(extractApiErrorMessage(err, 'Không thể nhân bản biểu mẫu.'))
    }
  }

  const handleConfirmActivate = async () => {
    if (!activatingTemplate) {
      return
    }
    try {
      const activated = await activateMutation.mutateAsync(activatingTemplate.id)
      toast.success(
        `Đã kích hoạt ${activated.formCode} v${activated.versionNo} sang trạng thái Đang áp dụng.`,
      )
      setActivatingTemplate(null)
    } catch (err: unknown) {
      toast.error(extractApiErrorMessage(err, 'Không thể kích hoạt phiên bản biểu mẫu.'))
    }
  }

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <span className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            DANH MỤC &amp; ĐỊNH GIÁ
          </span>
          <h1 className="mt-1 text-xl font-bold tracking-tight text-slate-900">
            Biểu mẫu &amp; Tham số Lâm sàng
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            Quản lý vòng đời biểu mẫu pháp lý (Bản nháp → Đang áp dụng → Ngừng áp dụng) theo Thông
            tư 25/2026/TT-BYT.
          </p>
        </div>

        {isAdmin && (
          <Button
            variant="primary"
            size="sm"
            leftIcon={<Plus className="h-3.5 w-3.5" />}
            onClick={() => setIsCreateOpen(true)}
          >
            Tạo bản nháp
          </Button>
        )}
      </div>

      {/* Unified Summary Strip */}
      <div className="grid grid-cols-2 divide-x divide-y divide-slate-200 rounded-md border border-[#E2E8F0] bg-white sm:grid-cols-4 sm:divide-y-0">
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Tổng phiên bản</p>
          <p className="mt-1 text-[15px] font-semibold text-slate-900 tabular-nums">
            {counts.total} phiên bản
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Đang áp dụng</p>
          <p className="mt-1 text-[15px] font-semibold text-emerald-700 tabular-nums">
            {counts.active}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Bản nháp</p>
          <p className="mt-1 text-[15px] font-semibold text-amber-700 tabular-nums">
            {counts.draft}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Ngừng áp dụng</p>
          <p className="mt-1 text-[15px] font-semibold text-slate-600 tabular-nums">
            {counts.retired}
          </p>
        </div>
      </div>

      <Card>
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-[#E2E8F0] px-4 py-3">
          <h2 className="text-[15px] font-bold tracking-tight text-slate-900">
            Danh sách phiên bản biểu mẫu KSK
          </h2>
          <span className="font-mono text-[11.5px] text-slate-400 uppercase">
            TT 25/2026/TT-BYT
          </span>
        </div>

        <div className="flex flex-wrap items-center justify-between gap-2.5 border-b border-[#E2E8F0] bg-white px-4 py-2.5">
          <div className="flex flex-1 flex-wrap items-center gap-2.5">
            <div className="w-full sm:w-72">
              <Input
                placeholder="Tìm mã mẫu, tiêu đề, căn cứ pháp lý..."
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                leftElement={<Search className="h-3.5 w-3.5" />}
              />
            </div>
            <div className="w-full sm:w-52">
              <Select
                aria-label="Lọc trạng thái biểu mẫu"
                value={statusFilter}
                onChange={(e) => setStatusFilter(e.target.value)}
                options={[
                  { value: '', label: 'Tất cả trạng thái' },
                  ...TEMPLATE_STATUSES.map((s) => ({
                    value: s,
                    label: TEMPLATE_STATUS_LABELS[s],
                  })),
                ]}
              />
            </div>
          </div>

          <span className="font-mono text-xs text-slate-500 tabular-nums">
            {displayedTemplates.length} phiên bản
          </span>
        </div>

        <CardContent className="p-0">
          {templatesQuery.isLoading ? (
            <div className="p-6">
              <PageLoader message="Đang tải danh sách biểu mẫu KSK..." />
            </div>
          ) : templatesQuery.isError ? (
            <div className="p-4">
              <Alert
                variant="error"
                title="Không tải được danh sách biểu mẫu"
                action={
                  <Button
                    variant="outline"
                    size="xs"
                    onClick={() => void templatesQuery.refetch()}
                  >
                    Thử tải lại
                  </Button>
                }
              >
                {extractApiErrorMessage(templatesQuery.error)}
              </Alert>
            </div>
          ) : (
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>MÃ &amp; PHIÊN BẢN</TableHead>
                  <TableHead>BIỂU MẪU &amp; CĂN CỨ</TableHead>
                  <TableHead>ĐỘ TUỔI · CHẾ ĐỘ</TableHead>
                  <TableHead className="text-right whitespace-nowrap">CHỈ TIÊU</TableHead>
                  <TableHead className="hidden 2xl:table-cell">HIỆU LỰC</TableHead>
                  <TableHead>TRẠNG THÁI</TableHead>
                  <TableHead className="text-right">THAO TÁC</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {displayedTemplates.length === 0 ? (
                  <EmptyTableState
                    colSpan={7}
                    title="Chưa có phiên bản biểu mẫu nào"
                    description="Thử thay đổi bộ lọc trạng thái hoặc khởi tạo bản nháp mới."
                  />
                ) : (
                  displayedTemplates.map((tpl) => (
                    <TableRow key={tpl.id}>
                      <TableCell className="whitespace-nowrap">
                        <span className="font-mono text-xs font-semibold text-slate-900">
                          {tpl.formCode}
                        </span>
                        <span className="mx-1 text-slate-300">·</span>
                        <span className="font-mono text-xs text-slate-500 tabular-nums">
                          v{tpl.versionNo}
                        </span>
                      </TableCell>
                      <TableCell className="max-w-[240px]">
                        <p className="line-clamp-1 font-medium text-slate-900" title={tpl.title}>
                          {tpl.title}
                        </p>
                        <p className="line-clamp-1 text-xs text-slate-500" title={tpl.legalBasis}>
                          {tpl.legalBasis}
                        </p>
                      </TableCell>
                      <TableCell className="max-w-[180px] text-xs">
                        <p className="font-medium text-slate-800 tabular-nums">
                          {tpl.maxAgeYears !== null
                            ? `${tpl.minAgeYears}–${tpl.maxAgeYears} tuổi`
                            : `≥ ${tpl.minAgeYears} tuổi`}
                        </p>
                        <p className="line-clamp-1 text-slate-500">
                          {CONCLUSION_MODE_LABELS[tpl.conclusionMode] ?? tpl.conclusionMode}
                        </p>
                      </TableCell>
                      <TableCell className="text-right font-mono text-xs font-semibold text-slate-800 tabular-nums">
                        {tpl.parameterCount}
                      </TableCell>
                      <TableCell className="hidden whitespace-nowrap font-mono text-xs text-slate-600 tabular-nums 2xl:table-cell">
                        {formatDate(tpl.effectiveFrom)} →{' '}
                        {tpl.effectiveTo ? formatDate(tpl.effectiveTo) : 'Hiện hành'}
                      </TableCell>
                      <TableCell>
                        <Badge variant={statusVariantMap[tpl.status]} withDot>
                          {TEMPLATE_STATUS_LABELS[tpl.status]}
                        </Badge>
                      </TableCell>
                      <TableCell className="text-right whitespace-nowrap">
                        <div className="inline-flex items-center justify-end gap-1.5">
                          <Button
                            variant="outline"
                            size="xs"
                            leftIcon={<Eye className="h-3.5 w-3.5" />}
                            onClick={() => navigate(`/catalog/templates/${tpl.id}`)}
                          >
                            Chỉ tiêu
                          </Button>

                          {isAdmin && (
                            <Button
                              variant="secondary"
                              size="xs"
                              leftIcon={<Copy className="h-3.5 w-3.5" />}
                              onClick={() => setCloningTemplate(tpl)}
                            >
                              Nhân bản
                            </Button>
                          )}

                          {isAdmin && tpl.status === 'DRAFT' && (
                            <Button
                              variant="primary"
                              size="xs"
                              leftIcon={<CheckCircle2 className="h-3.5 w-3.5" />}
                              onClick={() => setActivatingTemplate(tpl)}
                            >
                              Kích hoạt
                            </Button>
                          )}
                        </div>
                      </TableCell>
                    </TableRow>
                  ))
                )}
              </TableBody>
            </Table>
          )}
        </CardContent>

        <div className="flex items-center justify-between rounded-b-md border-t border-[#E2E8F0] bg-[#FAFBFC] px-4 py-2.5 text-xs text-slate-500">
          <span className="tabular-nums">
            Hiển thị <strong className="font-semibold text-slate-700">{displayedTemplates.length}</strong>{' '}
            / <strong className="font-semibold text-slate-700">{counts.total}</strong> phiên bản biểu mẫu
          </span>
          <span className="text-[11.5px] text-slate-400">
            Bản nháp → Đang áp dụng → Ngừng áp dụng
          </span>
        </div>
      </Card>

      {isAdmin && (
        <>
          <CreateTemplateModal
            isOpen={isCreateOpen}
            onClose={() => setIsCreateOpen(false)}
          />

          <ConfirmDialog
            isOpen={Boolean(cloningTemplate)}
            onClose={() => setCloningTemplate(null)}
            onConfirm={handleConfirmClone}
            isLoading={cloneMutation.isPending}
            title="Nhân bản biểu mẫu sang phiên bản mới"
            confirmText="Nhân bản sang Bản nháp"
            message={
              cloningTemplate ? (
                <span>
                  Hệ thống sẽ sao chép biểu mẫu{' '}
                  <strong className="font-mono">{cloningTemplate.formCode}</strong> (v
                  {cloningTemplate.versionNo}) cùng toàn bộ{' '}
                  <strong>{cloningTemplate.parameterCount} chỉ tiêu lâm sàng</strong> sang phiên
                  bản kế tiếp ở trạng thái <strong>Bản nháp</strong> để bạn chỉnh sửa.
                </span>
              ) : null
            }
          />

          <ConfirmDialog
            isOpen={Boolean(activatingTemplate)}
            onClose={() => setActivatingTemplate(null)}
            onConfirm={handleConfirmActivate}
            isLoading={activateMutation.isPending}
            title="Kích hoạt phiên bản biểu mẫu pháp lý"
            confirmText="Xác nhận Kích hoạt"
            confirmVariant="primary"
            message={
              activatingTemplate ? (
                <div className="space-y-2">
                  <p>
                    Kích hoạt biểu mẫu{' '}
                    <strong className="font-mono">{activatingTemplate.formCode}</strong> phiên
                    bản <strong>v{activatingTemplate.versionNo}</strong> sang trạng thái{' '}
                    <strong>Đang áp dụng</strong>?
                  </p>
                  <p className="rounded-md border border-amber-200 bg-amber-50 p-2.5 text-xs text-amber-900">
                    Lưu ý: Phiên bản <strong>Đang áp dụng</strong> hiện tại cùng mã biểu mẫu sẽ tự
                    động chuyển sang trạng thái <strong>Ngừng áp dụng</strong>, cấu trúc tham số của
                    bản mới sẽ khóa bất biến và thao tác được ghi nhận vào{' '}
                    <strong>nhật ký kiểm toán</strong>.
                  </p>
                </div>
              ) : null
            }
          />
        </>
      )}
    </div>
  )
}

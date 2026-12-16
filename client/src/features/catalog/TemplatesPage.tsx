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
  CardDescription,
  CardHeader,
  CardTitle,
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

  const templatesQuery = useTemplatesQuery({
    status: statusFilter || undefined,
  })
  const cloneMutation = useCloneTemplateMutation()
  const activateMutation = useActivateTemplateMutation()

  const displayedTemplates = useMemo(() => {
    const list = templatesQuery.data ?? []
    const kw = search.trim().toLowerCase()
    if (!kw) {
      return list
    }
    return list.filter(
      (t) =>
        t.formCode.toLowerCase().includes(kw) ||
        t.title.toLowerCase().includes(kw) ||
        t.legalBasis.toLowerCase().includes(kw),
    )
  }, [templatesQuery.data, search])

  const handleConfirmClone = async () => {
    if (!cloningTemplate) {
      return
    }
    try {
      const cloned = await cloneMutation.mutateAsync(cloningTemplate.id)
      toast.success(
        `Đã nhân bản sang phiên bản v${cloned.versionNo} (DRAFT) gồm ${cloned.parameters.length} tham số.`,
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
        `Đã kích hoạt ${activated.formCode} v${activated.versionNo} sang trạng thái ACTIVE.`,
      )
      setActivatingTemplate(null)
    } catch (err: unknown) {
      toast.error(extractApiErrorMessage(err, 'Không thể kích hoạt phiên bản biểu mẫu.'))
    }
  }

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <div className="flex items-center gap-2">
            <h1 className="text-lg font-bold text-slate-900">
              Phiên bản Biểu mẫu &amp; Tham số Lâm sàng
            </h1>
            {!isAdmin && <Badge variant="retired">Chế độ tra cứu</Badge>}
          </div>
          <p className="text-xs text-slate-500">
            Quản lý vòng đời biểu mẫu pháp lý (DRAFT → ACTIVE → RETIRED) theo Thông tư
            25/2026/TT-BYT.
          </p>
        </div>

        {isAdmin && (
          <Button
            variant="primary"
            leftIcon={<Plus className="h-4 w-4" />}
            onClick={() => setIsCreateOpen(true)}
          >
            Tạo mẫu DRAFT
          </Button>
        )}
      </div>

      <Card>
        <CardHeader className="bg-slate-50/50">
          <div>
            <CardTitle>Danh sách phiên bản biểu mẫu KSK</CardTitle>
            <CardDescription>
              Tổng số hiển thị: {displayedTemplates.length} phiên bản
            </CardDescription>
          </div>

          <div className="flex w-full flex-col gap-2.5 sm:w-auto sm:flex-row sm:items-center">
            <div className="w-full sm:w-64">
              <Input
                placeholder="Tìm mã mẫu, tiêu đề, căn cứ pháp lý..."
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                leftElement={<Search className="h-4 w-4" />}
              />
            </div>
            <div className="w-full sm:w-48">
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
        </CardHeader>

        <CardContent className="p-0">
          {templatesQuery.isLoading ? (
            <div className="p-6">
              <PageLoader message="Đang tải danh sách biểu mẫu KSK..." />
            </div>
          ) : templatesQuery.isError ? (
            <div className="p-5">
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
                  <TableHead>Mã biểu mẫu &amp; Phiên bản</TableHead>
                  <TableHead>Tiêu đề &amp; Căn cứ pháp lý</TableHead>
                  <TableHead>Độ tuổi / Chế độ KL</TableHead>
                  <TableHead className="text-center">Số tham số</TableHead>
                  <TableHead>Hiệu lực</TableHead>
                  <TableHead>Trạng thái</TableHead>
                  <TableHead className="text-right">Thao tác</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {displayedTemplates.length === 0 ? (
                  <EmptyTableState
                    colSpan={7}
                    title="Chưa có phiên bản biểu mẫu nào"
                    description="Thử thay đổi bộ lọc trạng thái hoặc khởi tạo mẫu DRAFT mới."
                  />
                ) : (
                  displayedTemplates.map((tpl) => (
                    <TableRow key={tpl.id}>
                      <TableCell>
                        <div className="flex items-center gap-1.5">
                          <span className="font-mono text-xs font-bold text-teal-800">
                            {tpl.formCode}
                          </span>
                          <Badge variant="info">v{tpl.versionNo}</Badge>
                        </div>
                      </TableCell>
                      <TableCell className="max-w-sm">
                        <p className="font-semibold text-slate-900">{tpl.title}</p>
                        <p className="mt-0.5 text-xs text-slate-500">{tpl.legalBasis}</p>
                      </TableCell>
                      <TableCell className="text-xs">
                        <p className="font-medium text-slate-800">
                          {tpl.maxAgeYears !== null
                            ? `${tpl.minAgeYears} – ${tpl.maxAgeYears} tuổi`
                            : `Từ đủ ${tpl.minAgeYears} tuổi trở lên`}
                        </p>
                        <p className="text-slate-500">
                          {CONCLUSION_MODE_LABELS[tpl.conclusionMode] ?? tpl.conclusionMode}
                        </p>
                      </TableCell>
                      <TableCell className="text-center">
                        <Badge variant="teal">{tpl.parameterCount} tham số</Badge>
                      </TableCell>
                      <TableCell className="text-xs text-slate-600">
                        {formatDate(tpl.effectiveFrom)} →{' '}
                        {tpl.effectiveTo ? formatDate(tpl.effectiveTo) : 'Hiện hành'}
                      </TableCell>
                      <TableCell>
                        <Badge variant={statusVariantMap[tpl.status]}>
                          {TEMPLATE_STATUS_LABELS[tpl.status]}
                        </Badge>
                      </TableCell>
                      <TableCell className="text-right">
                        <div className="inline-flex flex-wrap items-center justify-end gap-1.5">
                          <Button
                            variant="outline"
                            size="xs"
                            leftIcon={<Eye className="h-3.5 w-3.5" />}
                            onClick={() => navigate(`/catalog/templates/${tpl.id}`)}
                          >
                            Tham số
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
            confirmText="Nhân bản sang DRAFT"
            message={
              cloningTemplate ? (
                <span>
                  Hệ thống sẽ sao chép biểu mẫu{' '}
                  <strong className="font-mono">{cloningTemplate.formCode}</strong> (v
                  {cloningTemplate.versionNo}) cùng toàn bộ{' '}
                  <strong>{cloningTemplate.parameterCount} tham số lâm sàng</strong> sang phiên
                  bản kế tiếp ở trạng thái <strong>DRAFT</strong> để bạn chỉnh sửa.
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
                <div className="space-y-1.5">
                  <p>
                    Kích hoạt biểu mẫu{' '}
                    <strong className="font-mono">{activatingTemplate.formCode}</strong> phiên
                    bản <strong>v{activatingTemplate.versionNo}</strong> sang trạng thái{' '}
                    <strong>ACTIVE</strong>?
                  </p>
                  <p className="rounded-lg border border-amber-200 bg-amber-50 p-2 text-xs text-amber-900">
                    Lưu ý: Bản <strong>ACTIVE</strong> hiện tại cùng mã biểu mẫu sẽ tự động chuyển
                    sang trạng thái <strong>RETIRED</strong>, cấu trúc tham số của bản mới sẽ khóa
                    bất biến và thao tác được ghi nhận vào <strong>Audit Log</strong>.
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

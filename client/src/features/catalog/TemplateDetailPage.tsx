import {
  ArrowLeft,
  CheckCircle2,
  Copy,
  Edit3,
  Lock,
  Plus,
  Search,
  Trash2,
} from 'lucide-react'
import { useMemo, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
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
  APPLICABLE_GENDERS,
  APPLICABLE_GENDER_LABELS,
  CLINICAL_PARAMETER_DATA_TYPE_LABELS,
  CONCLUSION_MODE_LABELS,
  TEMPLATE_STATUS_LABELS,
  type TemplateStatus,
} from '../../shared/constants/domain'
import { formatDate } from '../../shared/utils/format'
import { useSpecialtiesQuery } from '../iam/hooks'
import { ClinicalParameterFormModal } from './components/ClinicalParameterFormModal'
import {
  useActivateTemplateMutation,
  useCloneTemplateMutation,
  useDeleteClinicalParameterMutation,
  useTemplateDetailQuery,
} from './hooks'
import { parseEnumOptionsJson } from './schemas'
import type { ClinicalParameterDefDto } from './types'

const statusVariantMap: Record<TemplateStatus, BadgeVariant> = {
  DRAFT: 'draft',
  ACTIVE: 'active',
  RETIRED: 'retired',
}

export function TemplateDetailPage() {
  const { id } = useParams<{ id: string }>()
  const { isAdmin } = useAuth()
  const navigate = useNavigate()
  const toast = useToast()

  const [specialtyFilter, setSpecialtyFilter] = useState('')
  const [genderFilter, setGenderFilter] = useState('')
  const [search, setSearch] = useState('')

  const [isParamModalOpen, setIsParamModalOpen] = useState(false)
  const [editingParam, setEditingParam] = useState<ClinicalParameterDefDto | null>(null)
  const [deletingParam, setDeletingParam] = useState<ClinicalParameterDefDto | null>(null)
  const [isCloneConfirmOpen, setIsCloneConfirmOpen] = useState(false)
  const [isActivateConfirmOpen, setIsActivateConfirmOpen] = useState(false)

  const detailQuery = useTemplateDetailQuery(id, {
    specialtyId: specialtyFilter || undefined,
    gender: genderFilter || undefined,
  })
  const leafSpecialtiesQuery = useSpecialtiesQuery({ onlyLeaf: true, activeOnly: true })

  const templateId = id ?? ''
  const cloneMutation = useCloneTemplateMutation()
  const activateMutation = useActivateTemplateMutation()
  const deleteParamMutation = useDeleteClinicalParameterMutation(templateId)

  const template = detailQuery.data
  const isDraft = template?.status === 'DRAFT'
  const canMutateParams = Boolean(isAdmin && isDraft)

  const displayedParams = useMemo(() => {
    const list = template?.parameters ?? []
    const kw = search.trim().toLowerCase()
    if (!kw) {
      return list
    }
    return list.filter(
      (p) =>
        p.paramCode.toLowerCase().includes(kw) ||
        p.paramName.toLowerCase().includes(kw) ||
        (p.subGroup?.toLowerCase().includes(kw) ?? false) ||
        (p.specialtyName?.toLowerCase().includes(kw) ?? false),
    )
  }, [template?.parameters, search])

  const nextDisplayOrder = useMemo(() => {
    const params = template?.parameters ?? []
    if (params.length === 0) {
      return 1
    }
    return Math.max(...params.map((p) => p.displayOrder)) + 1
  }, [template?.parameters])

  const handleConfirmClone = async () => {
    if (!template) {
      return
    }
    try {
      const cloned = await cloneMutation.mutateAsync(template.id)
      toast.success(
        `Đã nhân bản sang phiên bản v${cloned.versionNo} (DRAFT) để bạn chỉnh sửa tham số.`,
      )
      setIsCloneConfirmOpen(false)
      navigate(`/catalog/templates/${cloned.id}`)
    } catch (err: unknown) {
      toast.error(extractApiErrorMessage(err, 'Không thể nhân bản biểu mẫu.'))
    }
  }

  const handleConfirmActivate = async () => {
    if (!template) {
      return
    }
    try {
      const activated = await activateMutation.mutateAsync(template.id)
      toast.success(
        `Đã kích hoạt ${activated.formCode} v${activated.versionNo} sang trạng thái ACTIVE.`,
      )
      setIsActivateConfirmOpen(false)
    } catch (err: unknown) {
      toast.error(extractApiErrorMessage(err, 'Không thể kích hoạt biểu mẫu.'))
    }
  }

  const handleConfirmDeleteParam = async () => {
    if (!deletingParam) {
      return
    }
    try {
      await deleteParamMutation.mutateAsync(deletingParam.id)
      toast.success(`Đã xóa tham số "${deletingParam.paramName}".`)
      setDeletingParam(null)
    } catch (err: unknown) {
      toast.error(extractApiErrorMessage(err, 'Không thể xóa tham số lâm sàng.'))
    }
  }

  if (detailQuery.isLoading) {
    return <PageLoader message="Đang tải chi tiết biểu mẫu và danh sách tham số..." />
  }

  if (detailQuery.isError || !template) {
    return (
      <div className="space-y-4">
        <Link
          to="/catalog/templates"
          className="inline-flex items-center gap-1.5 text-xs font-semibold text-teal-700 hover:text-teal-800"
        >
          <ArrowLeft className="h-4 w-4" />
          Quay lại danh sách biểu mẫu
        </Link>
        <Alert
          variant="error"
          title="Không tải được chi tiết biểu mẫu"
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
          {extractApiErrorMessage(detailQuery.error, 'Biểu mẫu không tồn tại.')}
        </Alert>
      </div>
    )
  }

  return (
    <div className="space-y-5">
      {/* Breadcrumb & Actions */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="space-y-1">
          <Link
            to="/catalog/templates"
            className="inline-flex items-center gap-1.5 text-xs font-semibold text-teal-700 hover:text-teal-800"
          >
            <ArrowLeft className="h-3.5 w-3.5" />
            Danh sách phiên bản biểu mẫu
          </Link>
          <div className="flex flex-wrap items-center gap-2">
            <h1 className="text-lg font-bold text-slate-900">{template.title}</h1>
            <Badge variant={statusVariantMap[template.status]}>
              {TEMPLATE_STATUS_LABELS[template.status]}
            </Badge>
          </div>
          <p className="text-xs text-slate-600">
            Mã mẫu: <span className="font-mono font-semibold">{template.formCode}</span> • Phiên
            bản: <strong>v{template.versionNo}</strong> • Căn cứ: {template.legalBasis}
          </p>
        </div>

        {isAdmin && (
          <div className="flex flex-wrap items-center gap-2">
            <Button
              variant="secondary"
              size="sm"
              leftIcon={<Copy className="h-4 w-4" />}
              onClick={() => setIsCloneConfirmOpen(true)}
            >
              Nhân bản sang phiên bản mới
            </Button>

            {isDraft && (
              <>
                <Button
                  variant="outline"
                  size="sm"
                  leftIcon={<Plus className="h-4 w-4" />}
                  onClick={() => {
                    setEditingParam(null)
                    setIsParamModalOpen(true)
                  }}
                >
                  Thêm tham số
                </Button>
                <Button
                  variant="primary"
                  size="sm"
                  leftIcon={<CheckCircle2 className="h-4 w-4" />}
                  onClick={() => setIsActivateConfirmOpen(true)}
                >
                  Kích hoạt (Activate)
                </Button>
              </>
            )}
          </div>
        )}
      </div>

      {/* Legal Immutability Banner when ACTIVE or RETIRED */}
      {!isDraft && (
        <Alert
          variant={template.status === 'ACTIVE' ? 'info' : 'warning'}
          title={`Khóa bất biến pháp lý — Biểu mẫu đang ở trạng thái ${template.status}`}
        >
          <div className="flex flex-wrap items-center justify-between gap-2">
            <span>
              Theo quy định bảo toàn hồ sơ bệnh án / Giấy KSK pháp lý, phiên bản đã{' '}
              <strong>{template.status}</strong> được khóa chỉ đọc (Trigger cơ sở dữ liệu và tầng
              nghiệp vụ chặn mọi thao tác Thêm / Sửa / Xóa tham số).
              {isAdmin &&
                ' Để cập nhật bộ chỉ tiêu mới, hãy bấm "Nhân bản sang phiên bản mới" để tạo bản DRAFT.'}
            </span>
            <Badge variant="retired">
              <Lock className="h-3 w-3" />
              Chỉ đọc
            </Badge>
          </div>
        </Alert>
      )}

      {/* Template Summary Metadata */}
      <div className="grid grid-cols-1 gap-3.5 sm:grid-cols-4">
        <Card>
          <CardContent className="p-3.5">
            <p className="text-xs text-slate-500">Chế độ kết luận</p>
            <p className="mt-1 text-xs font-semibold text-slate-900">
              {CONCLUSION_MODE_LABELS[template.conclusionMode] ?? template.conclusionMode}
            </p>
          </CardContent>
        </Card>
        <Card>
          <CardContent className="p-3.5">
            <p className="text-xs text-slate-500">Độ tuổi áp dụng</p>
            <p className="mt-1 text-xs font-semibold text-slate-900">
              {template.maxAgeYears !== null
                ? `${template.minAgeYears} – ${template.maxAgeYears} tuổi`
                : `Từ đủ ${template.minAgeYears} tuổi trở lên`}
            </p>
          </CardContent>
        </Card>
        <Card>
          <CardContent className="p-3.5">
            <p className="text-xs text-slate-500">Thời hạn hiệu lực</p>
            <p className="mt-1 text-xs font-semibold text-slate-900">
              {formatDate(template.effectiveFrom)} →{' '}
              {template.effectiveTo ? formatDate(template.effectiveTo) : 'Hiện hành'}
            </p>
          </CardContent>
        </Card>
        <Card>
          <CardContent className="p-3.5">
            <p className="text-xs text-slate-500">Số tham số đang lọc</p>
            <p className="mt-1 text-sm font-bold text-teal-700">
              {displayedParams.length} tham số lâm sàng
            </p>
          </CardContent>
        </Card>
      </div>

      {/* Clinical Parameters Table */}
      <Card>
        <CardHeader className="bg-slate-50/50">
          <div>
            <CardTitle>Bộ tham số khám lâm sàng</CardTitle>
            <CardDescription>
              Lọc theo chuyên khoa lá và giới tính người khám để kiểm tra biểu mẫu động
            </CardDescription>
          </div>

          <div className="flex w-full flex-col gap-2.5 sm:w-auto sm:flex-row sm:items-center">
            <div className="w-full sm:w-56">
              <Input
                placeholder="Tìm mã, tên chỉ tiêu..."
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                leftElement={<Search className="h-4 w-4" />}
              />
            </div>
            <div className="w-full sm:w-56">
              <Select
                aria-label="Lọc theo chuyên khoa lá"
                value={specialtyFilter}
                onChange={(e) => setSpecialtyFilter(e.target.value)}
                options={[
                  { value: '', label: 'Tất cả chuyên khoa lá' },
                  ...(leafSpecialtiesQuery.data ?? []).map((s) => ({
                    value: s.id,
                    label: `${s.name} (${s.code})`,
                  })),
                ]}
              />
            </div>
            <div className="w-full sm:w-40">
              <Select
                aria-label="Lọc theo giới tính"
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
            </div>
          </div>
        </CardHeader>

        <CardContent className="p-0">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead className="w-14 text-center">TT</TableHead>
                <TableHead>Chuyên khoa lá</TableHead>
                <TableHead>Mã &amp; Tên tham số</TableHead>
                <TableHead>Kiểu dữ liệu</TableHead>
                <TableHead>Cấu hình Lựa chọn / Ngưỡng</TableHead>
                <TableHead>Giới tính / Bắt buộc</TableHead>
                {canMutateParams && <TableHead className="text-right">Thao tác</TableHead>}
              </TableRow>
            </TableHeader>
            <TableBody>
              {displayedParams.length === 0 ? (
                <EmptyTableState
                  colSpan={canMutateParams ? 7 : 6}
                  title="Chưa có tham số lâm sàng phù hợp"
                  description={
                    canMutateParams
                      ? 'Nhấn "Thêm tham số" để bổ sung chỉ tiêu khám vào phiên bản DRAFT.'
                      : 'Thử chọn chuyên khoa hoặc giới tính khác trên thanh bộ lọc.'
                  }
                />
              ) : (
                displayedParams.map((param) => {
                  const enumOpts =
                    param.dataType === 'ENUM'
                      ? parseEnumOptionsJson(param.enumOptionsJson)
                      : []

                  return (
                    <TableRow key={param.id}>
                      <TableCell className="text-center text-xs text-slate-500">
                        #{param.displayOrder}
                      </TableCell>
                      <TableCell>
                        <p className="text-xs font-semibold text-slate-800">
                          {param.specialtyName ?? '—'}
                        </p>
                        {param.subGroup && (
                          <p className="text-[11px] text-slate-500">Nhóm: {param.subGroup}</p>
                        )}
                      </TableCell>
                      <TableCell>
                        <p className="font-semibold text-slate-900">{param.paramName}</p>
                        <p className="font-mono text-xs text-teal-800">{param.paramCode}</p>
                      </TableCell>
                      <TableCell>
                        <Badge variant="info">
                          {CLINICAL_PARAMETER_DATA_TYPE_LABELS[param.dataType] ?? param.dataType}
                        </Badge>
                      </TableCell>
                      <TableCell className="max-w-xs text-xs text-slate-600">
                        {param.dataType === 'ENUM' && enumOpts.length > 0 ? (
                          <div className="flex flex-wrap gap-1">
                            {enumOpts.slice(0, 4).map((o) => (
                              <Badge key={o.code} variant="retired">
                                {o.label}
                              </Badge>
                            ))}
                            {enumOpts.length > 4 && (
                              <Badge variant="teal">+{enumOpts.length - 4} mục</Badge>
                            )}
                          </div>
                        ) : param.dataType === 'NUMERIC' ? (
                          <div className="space-y-0.5">
                            {param.unit && <p>Đơn vị: <strong>{param.unit}</strong></p>}
                            {(param.validMin !== null || param.validMax !== null) && (
                              <p>
                                Hợp lệ: [{param.validMin ?? '—'} .. {param.validMax ?? '—'}]
                              </p>
                            )}
                            {(param.normalMinMale !== null || param.normalMaxMale !== null) && (
                              <p>
                                BT Nam: {param.normalMinMale ?? '—'} – {param.normalMaxMale ?? '—'}
                              </p>
                            )}
                            {(param.normalMinFemale !== null || param.normalMaxFemale !== null) && (
                              <p>
                                BT Nữ: {param.normalMinFemale ?? '—'} –{' '}
                                {param.normalMaxFemale ?? '—'}
                              </p>
                            )}
                          </div>
                        ) : (
                          <span className="text-slate-400">—</span>
                        )}
                      </TableCell>
                      <TableCell>
                        <div className="flex flex-wrap items-center gap-1">
                          <Badge
                            variant={
                              param.applicableGender === 'FEMALE'
                                ? 'purple'
                                : param.applicableGender === 'MALE'
                                  ? 'info'
                                  : 'retired'
                            }
                          >
                            {APPLICABLE_GENDER_LABELS[param.applicableGender]}
                          </Badge>
                          {param.isRequired ? (
                            <Badge variant="teal">Bắt buộc</Badge>
                          ) : (
                            <Badge variant="retired">Tùy chọn</Badge>
                          )}
                        </div>
                      </TableCell>
                      {canMutateParams && (
                        <TableCell className="text-right">
                          <div className="inline-flex items-center gap-1.5">
                            <Button
                              variant="outline"
                              size="xs"
                              leftIcon={<Edit3 className="h-3.5 w-3.5" />}
                              onClick={() => {
                                setEditingParam(param)
                                setIsParamModalOpen(true)
                              }}
                            >
                              Sửa
                            </Button>
                            <Button
                              variant="ghost"
                              size="xs"
                              className="text-rose-600 hover:bg-rose-50 hover:text-rose-700"
                              leftIcon={<Trash2 className="h-3.5 w-3.5" />}
                              onClick={() => setDeletingParam(param)}
                            >
                              Xóa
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
        </CardContent>
      </Card>

      {canMutateParams && (
        <>
          <ClinicalParameterFormModal
            isOpen={isParamModalOpen}
            onClose={() => setIsParamModalOpen(false)}
            templateId={template.id}
            editingParam={editingParam}
            leafSpecialties={leafSpecialtiesQuery.data ?? []}
            defaultSpecialtyId={specialtyFilter || undefined}
            nextDisplayOrder={nextDisplayOrder}
          />

          <ConfirmDialog
            isOpen={Boolean(deletingParam)}
            onClose={() => setDeletingParam(null)}
            onConfirm={handleConfirmDeleteParam}
            isLoading={deleteParamMutation.isPending}
            title="Xóa tham số lâm sàng khỏi bản nháp"
            confirmText="Xóa tham số"
            confirmVariant="danger"
            message={
              deletingParam ? (
                <span>
                  Xóa tham số <strong>{deletingParam.paramName}</strong> (
                  <span className="font-mono">{deletingParam.paramCode}</span>) khỏi biểu mẫu
                  DRAFT hiện tại?
                </span>
              ) : null
            }
          />
        </>
      )}

      {isAdmin && (
        <>
          <ConfirmDialog
            isOpen={isCloneConfirmOpen}
            onClose={() => setIsCloneConfirmOpen(false)}
            onConfirm={handleConfirmClone}
            isLoading={cloneMutation.isPending}
            title="Nhân bản biểu mẫu sang phiên bản mới"
            confirmText="Nhân bản sang DRAFT"
            message={
              <span>
                Sao chép biểu mẫu <strong className="font-mono">{template.formCode}</strong> (v
                {template.versionNo}) sang phiên bản kế tiếp ở trạng thái{' '}
                <strong>DRAFT</strong> kèm toàn bộ bộ tham số hiện có?
              </span>
            }
          />

          <ConfirmDialog
            isOpen={isActivateConfirmOpen}
            onClose={() => setIsActivateConfirmOpen(false)}
            onConfirm={handleConfirmActivate}
            isLoading={activateMutation.isPending}
            title="Kích hoạt phiên bản biểu mẫu pháp lý"
            confirmText="Xác nhận Kích hoạt"
            message={
              <div className="space-y-1.5">
                <p>
                  Kích hoạt biểu mẫu <strong className="font-mono">{template.formCode}</strong>{' '}
                  phiên bản <strong>v{template.versionNo}</strong> sang trạng thái{' '}
                  <strong>ACTIVE</strong>?
                </p>
                <p className="rounded-lg border border-amber-200 bg-amber-50 p-2 text-xs text-amber-900">
                  Bản <strong>ACTIVE</strong> hiện tại sẽ tự động chuyển sang{' '}
                  <strong>RETIRED</strong>, cấu trúc tham số của bản mới sẽ khóa bất biến và
                  ghi nhận vào <strong>Audit Log</strong>.
                </p>
              </div>
            }
          />
        </>
      )}
    </div>
  )
}

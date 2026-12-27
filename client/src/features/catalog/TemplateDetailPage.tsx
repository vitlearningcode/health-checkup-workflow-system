import {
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
  CLINICAL_PARAMETER_DATA_TYPE_LABELS,
  TEMPLATE_STATUS_LABELS,
  type ApplicableGender,
  type TemplateStatus,
} from '../../shared/constants/domain'
import { useSpecialtiesQuery } from '../iam/hooks'
import { ClinicalParameterFormModal } from './components/ClinicalParameterFormModal'
import {
  useActivateTemplateMutation,
  useCloneTemplateMutation,
  useDeleteClinicalParameterMutation,
  useTemplateDetailQuery,
  useTemplatesQuery,
} from './hooks'
import { parseEnumOptionsJson } from './schemas'
import type { ClinicalParameterDefDto } from './types'

type GenderPreviewFilter = '' | 'MALE' | 'FEMALE'

const statusVariantMap: Record<TemplateStatus, BadgeVariant> = {
  DRAFT: 'draft',
  ACTIVE: 'active',
  RETIRED: 'retired',
}

function formatCompactLegalBasis(legalBasis: string): string {
  const matches = [...legalBasis.matchAll(/(\d+\/\d{4}\/TT-BYT)/gi)]
  if (matches.length > 0) {
    const latestCircular = matches[matches.length - 1][1].toUpperCase()
    return `TT ${latestCircular}`
  }
  return legalBasis
}

function formatRangePair(min: number | null, max: number | null): string | null {
  if (min === null && max === null) {
    return null
  }
  if (min !== null && max !== null) {
    return `${min}–${max}`
  }
  if (min !== null) {
    return `≥ ${min}`
  }
  return `≤ ${max}`
}

function formatParameterConstraints(
  param: ClinicalParameterDefDto,
  genderPreview: GenderPreviewFilter,
): { summary: string; fullTitle?: string } {
  if (param.dataType === 'TEXT') {
    return { summary: 'Mô tả lâm sàng' }
  }

  if (param.dataType === 'BOOLEAN') {
    return { summary: 'Có / Không' }
  }

  if (param.dataType === 'ENUM') {
    const opts = parseEnumOptionsJson(param.enumOptionsJson)
    if (opts.length === 0) {
      return { summary: 'Danh mục lựa chọn' }
    }
    const full = opts.map((o) => o.label).join(' / ')
    if (opts.length <= 5) {
      return { summary: full, fullTitle: full }
    }
    const first = opts[0].label
    const tenthOrMid = opts[Math.min(9, opts.length - 1)].label
    const tail = opts
      .slice(10)
      .map((o) => {
        const abbrMatch = /\(([^)]+)\)/.exec(o.label)
        return abbrMatch ? abbrMatch[1] : o.label
      })
      .join(', ')
    const condensed = tail ? `${first} .. ${tenthOrMid}, ${tail}` : `${first} .. ${tenthOrMid}`
    return { summary: condensed, fullTitle: full }
  }

  // NUMERIC
  const parts: string[] = []
  const unitSuffix = param.unit ? ` ${param.unit}` : ''
  const validRange = formatRangePair(param.validMin, param.validMax)
  if (validRange) {
    parts.push(`Hợp lệ: ${validRange}`)
  }

  const maleNormal = formatRangePair(param.normalMinMale, param.normalMaxMale)
  const femaleNormal = formatRangePair(param.normalMinFemale, param.normalMaxFemale)

  if (maleNormal && femaleNormal && maleNormal === femaleNormal) {
    parts.push(`Bình thường: ${maleNormal}${unitSuffix}`)
  } else if (genderPreview === 'MALE' && maleNormal) {
    parts.push(`Bình thường (Nam): ${maleNormal}${unitSuffix}`)
  } else if (genderPreview === 'FEMALE' && femaleNormal) {
    parts.push(`Bình thường (Nữ): ${femaleNormal}${unitSuffix}`)
  } else {
    if (maleNormal) {
      parts.push(`BT Nam: ${maleNormal}${unitSuffix}`)
    }
    if (femaleNormal) {
      parts.push(`BT Nữ: ${femaleNormal}${unitSuffix}`)
    }
  }

  if (parts.length === 0 && param.unit) {
    return { summary: `Đơn vị: ${param.unit}` }
  }

  const joined = parts.length > 0 ? parts.join(' · ') : 'Số định lượng'
  return { summary: joined, fullTitle: joined }
}

function formatGenderShort(gender: ApplicableGender): string {
  switch (gender) {
    case 'FEMALE':
      return 'Chỉ Nữ'
    case 'MALE':
      return 'Chỉ Nam'
    default:
      return 'Tất cả'
  }
}

export function TemplateDetailPage() {
  const { id } = useParams<{ id: string }>()
  const { isAdmin } = useAuth()
  const navigate = useNavigate()
  const toast = useToast()

  const [specialtyFilter, setSpecialtyFilter] = useState('')
  const [genderFilter, setGenderFilter] = useState<GenderPreviewFilter>('')
  const [search, setSearch] = useState('')

  const [isParamModalOpen, setIsParamModalOpen] = useState(false)
  const [editingParam, setEditingParam] = useState<ClinicalParameterDefDto | null>(null)
  const [deletingParam, setDeletingParam] = useState<ClinicalParameterDefDto | null>(null)
  const [isCloneConfirmOpen, setIsCloneConfirmOpen] = useState(false)
  const [isActivateConfirmOpen, setIsActivateConfirmOpen] = useState(false)

  // Fetch full template once so total counts, specialty counts, and clinical preview filters stay exact
  const detailQuery = useTemplateDetailQuery(id)
  const templatesListQuery = useTemplatesQuery(
    detailQuery.data ? { formCode: detailQuery.data.formCode } : undefined,
  )
  const leafSpecialtiesQuery = useSpecialtiesQuery({ onlyLeaf: true, activeOnly: true })

  const templateId = id ?? ''
  const cloneMutation = useCloneTemplateMutation()
  const activateMutation = useActivateTemplateMutation()
  const deleteParamMutation = useDeleteClinicalParameterMutation(templateId)

  const template = detailQuery.data
  const isDraft = template?.status === 'DRAFT'
  const canMutateParams = Boolean(isAdmin && isDraft)

  const allParams = useMemo(() => template?.parameters ?? [], [template?.parameters])

  const distinctTemplateSpecialties = useMemo(() => {
    const map = new Map<string, { id: string; name: string; code: string | null }>()
    for (const p of allParams) {
      if (!map.has(p.specialtyId)) {
        map.set(p.specialtyId, {
          id: p.specialtyId,
          name: p.specialtyName ?? p.specialtyCode ?? p.specialtyId,
          code: p.specialtyCode,
        })
      }
    }
    return Array.from(map.values())
  }, [allParams])

  const specialtyFilterOptions = useMemo(() => {
    const catalogLeaves = leafSpecialtiesQuery.data ?? []
    const source =
      catalogLeaves.length > 0
        ? catalogLeaves.map((s) => ({ id: s.id, label: s.name }))
        : distinctTemplateSpecialties.map((s) => ({ id: s.id, label: s.name }))
    const countLabel =
      distinctTemplateSpecialties.length > 0
        ? `Tất cả ${distinctTemplateSpecialties.length} chuyên khoa lá`
        : 'Tất cả chuyên khoa lá'
    return [
      { value: '', label: countLabel },
      ...source.map((item) => ({ value: item.id, label: item.label })),
    ]
  }, [leafSpecialtiesQuery.data, distinctTemplateSpecialties])

  const displayedParams = useMemo(() => {
    const kw = search.trim().toLowerCase()
    return allParams.filter((p) => {
      if (specialtyFilter && p.specialtyId !== specialtyFilter) {
        return false
      }
      if (genderFilter === 'MALE' && p.applicableGender === 'FEMALE') {
        return false
      }
      if (genderFilter === 'FEMALE' && p.applicableGender === 'MALE') {
        return false
      }
      if (!kw) {
        return true
      }
      return (
        p.paramCode.toLowerCase().includes(kw) ||
        p.paramName.toLowerCase().includes(kw) ||
        (p.subGroup?.toLowerCase().includes(kw) ?? false) ||
        (p.specialtyName?.toLowerCase().includes(kw) ?? false)
      )
    })
  }, [allParams, specialtyFilter, genderFilter, search])

  const nextDisplayOrder = useMemo(() => {
    if (allParams.length === 0) {
      return 1
    }
    return Math.max(...allParams.map((p) => p.displayOrder)) + 1
  }, [allParams])

  const nextCloneVersionNo = useMemo(() => {
    if (!template) {
      return 2
    }
    const versions = (templatesListQuery.data ?? [])
      .filter((t) => t.formCode === template.formCode)
      .map((t) => t.versionNo)
    const maxVersion = Math.max(template.versionNo, ...versions)
    return maxVersion + 1
  }, [template, templatesListQuery.data])

  const handleConfirmClone = async () => {
    if (!template) {
      return
    }
    try {
      const cloned = await cloneMutation.mutateAsync(template.id)
      toast.success(
        `Đã nhân bản sang phiên bản v${cloned.versionNo} (Bản nháp) để bạn chỉnh sửa tham số.`,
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
        `Đã kích hoạt ${activated.formCode} v${activated.versionNo} sang trạng thái Đang áp dụng.`,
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
      toast.success(`Đã xóa chỉ tiêu "${deletingParam.paramName}".`)
      setDeletingParam(null)
    } catch (err: unknown) {
      toast.error(extractApiErrorMessage(err, 'Không thể xóa tham số lâm sàng.'))
    }
  }

  if (detailQuery.isLoading) {
    return <PageLoader message="Đang tải chi tiết biểu mẫu và danh sách chỉ tiêu..." />
  }

  if (detailQuery.isError || !template) {
    return (
      <div className="space-y-4">
        <Link
          to="/catalog/templates"
          className="inline-flex items-center gap-1.5 text-xs font-semibold text-[#0F766E] hover:underline"
        >
          ← Quay lại danh sách biểu mẫu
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

  const compactLegal = formatCompactLegalBasis(template.legalBasis)
  const ageRangeLabel =
    template.maxAgeYears !== null
      ? `${template.minAgeYears}–${template.maxAgeYears} tuổi`
      : `≥ ${template.minAgeYears} tuổi`

  return (
    <div className="space-y-4">
      {/* Page Header — Figma Swiss Clinical Workstation */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="min-w-0 flex-1">
          <div className="flex flex-wrap items-center gap-2.5">
            <span className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
              CHI TIẾT PHIÊN BẢN BIỂU MẪU
            </span>
            <Badge variant={statusVariantMap[template.status]} withDot>
              {TEMPLATE_STATUS_LABELS[template.status]}
            </Badge>
          </div>
          <h1 className="mt-1 text-xl font-bold tracking-tight text-slate-900">
            {template.title}
          </h1>
        </div>

        {isAdmin && (
          <div className="flex flex-wrap items-center gap-2">
            <Button
              variant="secondary"
              size="sm"
              leftIcon={<Copy className="h-3.5 w-3.5" />}
              onClick={() => setIsCloneConfirmOpen(true)}
            >
              Nhân bản sang v{nextCloneVersionNo} (Bản nháp)
            </Button>

            {isDraft && (
              <>
                <Button
                  variant="outline"
                  size="sm"
                  leftIcon={<Plus className="h-3.5 w-3.5" />}
                  onClick={() => {
                    setEditingParam(null)
                    setIsParamModalOpen(true)
                  }}
                >
                  Thêm chỉ tiêu
                </Button>
                <Button
                  variant="primary"
                  size="sm"
                  leftIcon={<CheckCircle2 className="h-3.5 w-3.5" />}
                  onClick={() => setIsActivateConfirmOpen(true)}
                >
                  Kích hoạt biểu mẫu
                </Button>
              </>
            )}
          </div>
        )}
      </div>

      {/* Compact 1-line Legal Immutability / Authoring Strip */}
      {!isDraft ? (
        <div className="flex items-center gap-2 rounded-md border border-[#E2E8F0] bg-[#F8FAFC] px-3.5 py-2 text-[13px] text-slate-700">
          <Lock className="h-3.5 w-3.5 shrink-0 text-slate-500" />
          <span>
            {template.status === 'ACTIVE'
              ? 'Phiên bản đang hiệu lực — cấu trúc tham số được khóa bất biến để bảo toàn hồ sơ pháp lý.'
              : 'Phiên bản đã ngừng áp dụng — cấu trúc tham số được khóa bất biến để lưu trữ hồ sơ pháp lý.'}
          </span>
        </div>
      ) : (
        <div className="flex items-center gap-2 rounded-md border border-amber-200 bg-amber-50/60 px-3.5 py-2 text-[13px] text-amber-900">
          <Edit3 className="h-3.5 w-3.5 shrink-0 text-amber-700" />
          <span>
            Phiên bản nháp — cho phép thêm, sửa, xóa chỉ tiêu lâm sàng trước khi kích hoạt pháp lý.
          </span>
        </div>
      )}

      {/* 4-Column Unified Summary Strip */}
      <div className="grid grid-cols-1 divide-y divide-slate-200 rounded-md border border-[#E2E8F0] bg-white sm:grid-cols-2 sm:divide-y-0 lg:grid-cols-4 lg:divide-x">
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Mã biểu mẫu</p>
          <p className="mt-1 truncate font-mono text-[14px] font-semibold text-slate-900">
            {template.formCode}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Căn cứ pháp lý</p>
          <p
            className="mt-1 truncate font-mono text-[14px] font-semibold text-slate-900"
            title={template.legalBasis}
          >
            {compactLegal}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Độ tuổi</p>
          <p className="mt-1 text-[14px] font-semibold text-slate-900 tabular-nums">
            {ageRangeLabel}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Tổng tham số</p>
          <p className="mt-1 text-[14px] font-semibold text-slate-900 tabular-nums">
            {allParams.length} chỉ tiêu / {distinctTemplateSpecialties.length} khoa lá
          </p>
        </div>
      </div>

      {/* Clinical Parameters Table Card */}
      <Card>
        {/* Card Header */}
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-[#E2E8F0] px-4 py-3">
          <h2 className="text-[15px] font-bold tracking-tight text-slate-900">
            Danh sách chỉ tiêu
          </h2>
          <span className="font-mono text-[11.5px] font-medium tracking-wider text-slate-400 uppercase">
            {template.formCode} · V{template.versionNo}
          </span>
        </div>

        {/* Filter Toolbar */}
        <div className="flex flex-wrap items-center justify-between gap-2.5 border-b border-[#E2E8F0] bg-white px-4 py-2.5">
          <div className="flex flex-1 flex-wrap items-center gap-2.5">
            <div className="w-full sm:w-64">
              <Input
                placeholder="Tìm mã, tên chỉ tiêu..."
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                leftElement={<Search className="h-3.5 w-3.5" />}
              />
            </div>
            <div className="w-full sm:w-56">
              <Select
                aria-label="Lọc theo chuyên khoa lá"
                value={specialtyFilter}
                onChange={(e) => setSpecialtyFilter(e.target.value)}
                options={specialtyFilterOptions}
              />
            </div>
            <div className="w-full sm:w-68">
              <Select
                aria-label="Xem trước theo giới tính người khám"
                value={genderFilter}
                onChange={(e) => setGenderFilter(e.target.value as GenderPreviewFilter)}
                options={[
                  { value: '', label: 'Xem trước theo người khám: Tất cả' },
                  { value: 'MALE', label: 'Người khám: Nam' },
                  { value: 'FEMALE', label: 'Người khám: Nữ' },
                ]}
              />
            </div>
          </div>

          <span className="font-mono text-xs text-slate-500 tabular-nums">
            {displayedParams.length} chỉ tiêu
          </span>
        </div>

        {/* High-Density 6-Column Table */}
        <CardContent className="p-0">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead className="w-12">TT</TableHead>
                <TableHead className="w-44">CHUYÊN KHOA LÁ</TableHead>
                <TableHead>MÃ &amp; TÊN CHỈ TIÊU</TableHead>
                <TableHead className="w-28">KIỂU DỮ LIỆU</TableHead>
                <TableHead>NGƯỠNG HỢP LỆ / GIÁ TRỊ BÌNH THƯỜNG</TableHead>
                <TableHead className="w-40">ÁP DỤNG</TableHead>
                {canMutateParams && <TableHead className="w-28 text-right">THAO TÁC</TableHead>}
              </TableRow>
            </TableHeader>
            <TableBody>
              {displayedParams.length === 0 ? (
                <EmptyTableState
                  colSpan={canMutateParams ? 7 : 6}
                  title="Không có chỉ tiêu lâm sàng phù hợp"
                  description={
                    canMutateParams
                      ? 'Nhấn "Thêm chỉ tiêu" để bổ sung tham số khám vào phiên bản DRAFT.'
                      : 'Thử thay đổi bộ lọc chuyên khoa lá, giới tính xem trước hoặc từ khóa tìm kiếm.'
                  }
                />
              ) : (
                displayedParams.map((param, idx) => {
                  const constraint = formatParameterConstraints(param, genderFilter)
                  const genderText = formatGenderShort(param.applicableGender)
                  const requiredText = param.isRequired ? 'Bắt buộc' : 'Tùy chọn'

                  return (
                    <TableRow key={param.id}>
                      <TableCell className="font-mono text-xs text-slate-400 tabular-nums">
                        {String(idx + 1).padStart(2, '0')}
                      </TableCell>
                      <TableCell className="font-medium whitespace-nowrap text-slate-800">
                        {param.specialtyName ?? '—'}
                      </TableCell>
                      <TableCell>
                        <p className="font-mono text-xs font-medium text-slate-900">
                          {param.paramCode}
                        </p>
                        <p
                          className="line-clamp-1 text-[13px] text-slate-600"
                          title={param.paramName}
                        >
                          {param.paramName}
                        </p>
                      </TableCell>
                      <TableCell className="text-[11.5px] whitespace-nowrap text-slate-600">
                        {CLINICAL_PARAMETER_DATA_TYPE_LABELS[param.dataType]}
                      </TableCell>
                      <TableCell className="max-w-md text-[12.5px] text-slate-600 tabular-nums">
                        <span className="line-clamp-1" title={constraint.fullTitle}>
                          {constraint.summary}
                        </span>
                      </TableCell>
                      <TableCell className="whitespace-nowrap text-[12.5px]">
                        <span
                          className={
                            param.applicableGender !== 'ALL'
                              ? 'font-medium text-slate-900'
                              : 'text-slate-600'
                          }
                        >
                          {genderText}
                        </span>
                        <span className="mx-1.5 text-slate-300">·</span>
                        <span
                          className={
                            param.isRequired ? 'text-slate-700' : 'text-slate-500'
                          }
                        >
                          {requiredText}
                        </span>
                      </TableCell>
                      {canMutateParams && (
                        <TableCell className="text-right whitespace-nowrap">
                          <div className="inline-flex items-center gap-1">
                            <Button
                              variant="outline"
                              size="xs"
                              leftIcon={<Edit3 className="h-3 w-3" />}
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
                              className="text-red-600 hover:bg-red-50 hover:text-red-700"
                              aria-label={`Xóa ${param.paramCode}`}
                              onClick={() => setDeletingParam(param)}
                            >
                              <Trash2 className="h-3.5 w-3.5" />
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

        {/* Table Footer */}
        <div className="flex flex-wrap items-center justify-between gap-2 rounded-b-md border-t border-[#E2E8F0] bg-[#FAFBFC] px-4 py-2.5 text-xs text-slate-500">
          <span className="tabular-nums">
            Hiển thị <strong className="font-semibold text-slate-700">{displayedParams.length}</strong>{' '}
            / <strong className="font-semibold text-slate-700">{allParams.length}</strong> chỉ tiêu
          </span>
          <span className="font-mono text-[11.5px] text-slate-400" title={template.legalBasis}>
            {compactLegal}
          </span>
        </div>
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
            title="Xóa chỉ tiêu khỏi bản nháp"
            confirmText="Xóa chỉ tiêu"
            confirmVariant="danger"
            message={
              deletingParam ? (
                <span>
                  Xóa chỉ tiêu <strong>{deletingParam.paramName}</strong> (
                  <span className="font-mono">{deletingParam.paramCode}</span>) khỏi bản nháp hiện
                  tại?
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
            confirmText={`Nhân bản sang v${nextCloneVersionNo} (Bản nháp)`}
            message={
              <span>
                Sao chép biểu mẫu <strong className="font-mono">{template.formCode}</strong> (v
                {template.versionNo}) sang phiên bản{' '}
                <strong>v{nextCloneVersionNo} (Bản nháp)</strong> kèm toàn bộ {allParams.length}{' '}
                chỉ tiêu hiện có?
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
              <div className="space-y-2">
                <p>
                  Kích hoạt biểu mẫu <strong className="font-mono">{template.formCode}</strong>{' '}
                  phiên bản <strong>v{template.versionNo}</strong> sang trạng thái{' '}
                  <strong>Đang áp dụng</strong>?
                </p>
                <p className="rounded-md border border-amber-200 bg-amber-50 p-2.5 text-xs text-amber-900">
                  Phiên bản <strong>Đang áp dụng</strong> hiện tại sẽ tự động chuyển sang{' '}
                  <strong>Ngừng áp dụng</strong>, cấu trúc tham số của bản mới sẽ khóa bất biến và
                  ghi nhận vào <strong>nhật ký kiểm toán</strong>.
                </p>
              </div>
            }
          />
        </>
      )}
    </div>
  )
}

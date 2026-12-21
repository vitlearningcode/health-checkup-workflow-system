import {
  ArrowLeft,
  CheckCircle2,
  ClipboardList,
  Layers,
  PlusCircle,
  RefreshCw,
  RotateCcw,
  Save,
  ShieldOff,
  Sparkles,
} from 'lucide-react'
import { useMemo, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { useAuth } from '../../app/useAuth'
import {
  extractApiErrorMessage,
  isConcurrencyConflictError,
} from '../../shared/api/problemDetails'
import {
  Alert,
  Badge,
  Button,
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
  PageLoader,
  useToast,
} from '../../shared/components/ui'
import {
  EXAM_CASE_STATUS_LABELS,
  EXAM_PURPOSE_LABELS,
  HEALTH_CLASSIFICATIONS,
  HEALTH_CLASSIFICATION_LABELS,
  PATIENT_GENDER_LABELS,
  STATION_ORDER_SOURCE_LABELS,
  STATION_STATUS_LABELS,
  getExamCaseStatusBadgeVariant,
  getStationStatusBadgeVariant,
  type HealthClassification,
} from '../../shared/constants/domain'
import { cn } from '../../shared/utils/cn'
import { calculateAgeYears, formatCurrencyVnd, formatDateTime } from '../../shared/utils/format'
import { useExamCaseDetailQuery } from '../reception/hooks'
import { DynamicParameterField } from './components/DynamicParameterField'
import { ExemptStationModal } from './components/ExemptStationModal'
import { MedicalHistoryModal } from './components/MedicalHistoryModal'
import { ReopenStationModal } from './components/ReopenStationModal'
import { SupplementalOrderDrawer } from './components/SupplementalOrderDrawer'
import { useClinicalStationDetailQuery, useExamineStationMutation } from './hooks'
import {
  applyNormalDefaultsToDraft,
  buildObservationInput,
  createInitialParameterDraft,
  createInitialStationDraft,
  validateStationDraftBeforeSubmit,
} from './schemas'
import type { ClinicalStationDetailDto, ParameterDraftValue, StationDraftState } from './types'

export function ClinicalStationExamPage() {
  const { caseId, stationId } = useParams<{ caseId: string; stationId: string }>()
  const detailQuery = useClinicalStationDetailQuery(caseId, stationId)

  if (detailQuery.isLoading) {
    return <PageLoader message="Đang tải biểu mẫu khám động của trạm..." />
  }

  if (detailQuery.isError || !detailQuery.data) {
    return (
      <div className="space-y-3">
        <Link
          to="/clinical-stations"
          className="inline-flex items-center gap-1 text-xs font-medium text-slate-500 hover:text-[#0F766E]"
        >
          <ArrowLeft className="h-3.5 w-3.5" />
          Quay lại Hàng đợi Khám chuyên khoa
        </Link>
        <Alert variant="error" title="Không tải được chi tiết trạm khám">
          {extractApiErrorMessage(detailQuery.error)}
        </Alert>
      </div>
    )
  }

  const detail = detailQuery.data

  return (
    <ClinicalStationExamInner
      key={`${detail.stationId}-${detail.rowVersion}-${detail.status}`}
      detail={detail}
      onReloadLatest={async () => {
        await detailQuery.refetch()
      }}
    />
  )
}

function ClinicalStationExamInner({
  detail,
  onReloadLatest,
}: {
  detail: ClinicalStationDetailDto
  onReloadLatest: () => Promise<void>
}) {
  const { isAdmin, practitioner } = useAuth()
  const toast = useToast()
  const examineMutation = useExamineStationMutation()
  const examCaseQuery = useExamCaseDetailQuery(detail.examCaseId)

  const [draft, setDraft] = useState<StationDraftState>(() => createInitialStationDraft(detail))
  const [submitError, setSubmitError] = useState<string | null>(null)
  const [conflictDetected, setConflictDetected] = useState(false)
  const [isReloading, setIsReloading] = useState(false)

  const [showHistory, setShowHistory] = useState(false)
  const [showExempt, setShowExempt] = useState(false)
  const [showReopen, setShowReopen] = useState(false)
  const [showSupplemental, setShowSupplemental] = useState(false)

  const isAmended = detail.caseStatus === 'AMENDED'
  const isCaseEditable =
    detail.caseStatus === 'IN_PROGRESS' ||
    detail.caseStatus === 'READY_FOR_CONCLUSION' ||
    isAmended
  const isStationLocked =
    detail.status === 'EXEMPTED' ||
    (detail.status === 'COMPLETED' && !isAmended) ||
    !isCaseEditable
  const canExempt = detail.allowExemption && detail.status !== 'EXEMPTED' && isCaseEditable
  const canReopen =
    (detail.status === 'COMPLETED' || detail.status === 'EXEMPTED') && isCaseEditable
  const isOnDemand = detail.purposeType === 'ON_DEMAND'

  const hasNoiAuthority =
    isAdmin || Boolean(practitioner?.assignedSpecialties.some((s) => s.code === 'NOI'))
  const showBatchLink = hasNoiAuthority && detail.specialtyCode.startsWith('NOI_')

  const existingStationSpecialtyIds = useMemo(
    () => (examCaseQuery.data?.stations ?? []).map((s) => s.specialtyId),
    [examCaseQuery.data?.stations],
  )
  const existingPendingDiagnosticServiceIds = useMemo(
    () =>
      (examCaseQuery.data?.diagnosticOrders ?? [])
        .filter((o) => o.status === 'ORDERED')
        .map((o) => o.diagnosticServiceId),
    [examCaseQuery.data?.diagnosticOrders],
  )

  const groupedParameters = useMemo(() => {
    const groups = new Map<string, typeof detail.parameters>()
    for (const p of detail.parameters) {
      const key = p.subGroup?.trim() || detail.specialtyName
      const bucket = groups.get(key)
      if (bucket) {
        bucket.push(p)
      } else {
        groups.set(key, [p])
      }
    }
    return Array.from(groups.entries())
  }, [detail.parameters, detail.specialtyName])

  const age = calculateAgeYears(detail.dateOfBirth)
  const v = detail.vitalSigns

  const updateParameter = (paramId: string, nextValue: ParameterDraftValue) => {
    setDraft((prev) => ({
      ...prev,
      observations: {
        ...prev.observations,
        [paramId]: nextValue,
      },
    }))
  }

  const handleReload = async () => {
    setIsReloading(true)
    setSubmitError(null)
    setConflictDetected(false)
    try {
      await onReloadLatest()
      toast.info('Đã tải lại dữ liệu trạm khám mới nhất.')
    } finally {
      setIsReloading(false)
    }
  }

  const handleSubmit = async (targetStatus: 'IN_PROGRESS' | 'COMPLETED') => {
    setSubmitError(null)
    setConflictDetected(false)

    const validationError = validateStationDraftBeforeSubmit(detail, draft, targetStatus)
    if (validationError) {
      setSubmitError(validationError)
      return
    }

    const observations = detail.parameters.map((param) => {
      const pDraft = draft.observations[param.parameterDefId] ?? createInitialParameterDraft(param)
      return buildObservationInput(param, pDraft, detail.gender)
    })

    try {
      const updated = await examineMutation.mutateAsync({
        caseId: detail.examCaseId,
        stationId: detail.stationId,
        payload: {
          targetStatus,
          specialtyConclusion:
            draft.specialtyConclusion.trim() === '' ? null : draft.specialtyConclusion.trim(),
          specialtyClassification: isOnDemand ? null : draft.specialtyClassification,
          observations,
          rowVersion: detail.rowVersion,
          reason: draft.reason.trim() === '' ? null : draft.reason.trim(),
        },
      })

      toast.success(
        targetStatus === 'COMPLETED'
          ? `Đã hoàn tất trạm khám "${updated.specialtyName}" (v${updated.rowVersion}).`
          : `Đã lưu nháp trạm khám "${updated.specialtyName}" (v${updated.rowVersion}).`,
      )
      await onReloadLatest()
    } catch (err: unknown) {
      if (isConcurrencyConflictError(err)) {
        setConflictDetected(true)
      }
      setSubmitError(extractApiErrorMessage(err, 'Không thể lưu kết quả khám chuyên khoa.'))
    }
  }

  return (
    <div className="space-y-4">
      {/* Top Action Bar */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <div className="flex flex-wrap items-center gap-3">
            <Link
              to="/clinical-stations"
              className="inline-flex items-center gap-1 text-xs font-medium text-slate-500 transition-colors hover:text-[#0F766E]"
            >
              <ArrowLeft className="h-3.5 w-3.5" />
              Hàng đợi chuyên khoa
            </Link>
            {showBatchLink && (
              <Link
                to={`/clinical-stations/${detail.examCaseId}/internal-medicine`}
                className="inline-flex items-center gap-1 text-xs font-semibold text-[#0F766E] hover:underline"
              >
                <Layers className="h-3.5 w-3.5" />
                Khám gom Nội khoa (a–h)
              </Link>
            )}
          </div>

          <div className="mt-1 flex flex-wrap items-center gap-2.5">
            <h1 className="text-xl font-bold tracking-tight text-slate-900">
              {detail.specialtyName}
            </h1>
            <span className="font-mono text-xs text-slate-500">{detail.specialtyCode}</span>
            <Badge variant={getStationStatusBadgeVariant(detail.status)} withDot>
              {STATION_STATUS_LABELS[detail.status]}
            </Badge>
            <Badge variant={getExamCaseStatusBadgeVariant(detail.caseStatus)} withDot>
              {EXAM_CASE_STATUS_LABELS[detail.caseStatus]}
            </Badge>
          </div>
          <p className="mt-0.5 font-mono text-xs text-slate-500 tabular-nums">
            {detail.caseCode} · {detail.templateFormCode} · v{detail.rowVersion}
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <Button
            variant="outline"
            size="sm"
            leftIcon={<ClipboardList className="h-3.5 w-3.5" />}
            onClick={() => setShowHistory(true)}
          >
            Xem 22 câu tiền sử
          </Button>
          {isCaseEditable && (
            <Button
              variant="secondary"
              size="sm"
              leftIcon={<PlusCircle className="h-3.5 w-3.5" />}
              onClick={() => setShowSupplemental(true)}
            >
              Chỉ định bổ sung
            </Button>
          )}
          {canExempt && (
            <Button
              variant="outline"
              size="sm"
              leftIcon={<ShieldOff className="h-3.5 w-3.5" />}
              onClick={() => setShowExempt(true)}
            >
              Miễn khám
            </Button>
          )}
          {canReopen && (
            <Button
              variant="outline"
              size="sm"
              leftIcon={<RotateCcw className="h-3.5 w-3.5" />}
              onClick={() => setShowReopen(true)}
            >
              Mở lại trạm
            </Button>
          )}
        </div>
      </div>

      {/* Unified Patient + Vitals Summary Strip */}
      <div className="grid grid-cols-1 divide-y divide-[#E2E8F0] rounded-md border border-[#E2E8F0] bg-white md:grid-cols-2 md:divide-y-0 xl:grid-cols-4 xl:divide-x">
        <div className="px-4 py-3">
          <p className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            Người khám
          </p>
          <p className="mt-1 truncate text-[14px] font-semibold text-slate-900">
            {detail.patientFullName}
          </p>
          <p className="font-mono text-[11.5px] text-slate-500 tabular-nums">
            {PATIENT_GENDER_LABELS[detail.gender]}
            {age !== null ? ` · ${age}t` : ''} · {detail.citizenId}
          </p>
        </div>

        <div className="px-4 py-3">
          <p className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            Thể lực (Sinh hiệu)
          </p>
          {v ? (
            <>
              <p className="mt-1 font-mono text-[13.5px] font-semibold text-slate-900 tabular-nums">
                {v.heightCm ?? '—'} cm · {v.weightKg ?? '—'} kg · BMI{' '}
                {v.bmi !== null ? v.bmi.toFixed(1) : '—'}
              </p>
              <p className="font-mono text-[11.5px] text-slate-500 tabular-nums">
                {v.physicalClassification
                  ? `Thể lực: ${HEALTH_CLASSIFICATION_LABELS[v.physicalClassification as HealthClassification]}`
                  : 'Chưa phân loại thể lực'}
              </p>
            </>
          ) : (
            <p className="mt-1 text-xs text-slate-400">Chưa đo sinh hiệu</p>
          )}
        </div>

        <div className="px-4 py-3">
          <p className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            Dấu hiệu sinh tồn
          </p>
          {v ? (
            <>
              <p className="mt-1 font-mono text-[13.5px] font-semibold text-slate-900 tabular-nums">
                HA {v.systolicBp ?? '—'}/{v.diastolicBp ?? '—'} mmHg
              </p>
              <p className="font-mono text-[11.5px] text-slate-500 tabular-nums">
                Mạch {v.pulseRate ?? '—'} l/p · T° {v.temperatureC ?? '—'}°C
              </p>
            </>
          ) : (
            <p className="mt-1 text-xs text-slate-400">—</p>
          )}
        </div>

        <div className="px-4 py-3">
          <p className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            Nguồn chỉ định &amp; Mục đích
          </p>
          <p className="mt-1 text-[13px] font-semibold text-slate-900">
            {STATION_ORDER_SOURCE_LABELS[detail.orderSource]}
          </p>
          <p className="truncate font-mono text-[11.5px] text-slate-500 tabular-nums">
            {EXAM_PURPOSE_LABELS[detail.purposeType]} · {formatCurrencyVnd(detail.priceSnapshot)}
          </p>
        </div>
      </div>

      {/* Conflict / Error / Status Banners */}
      {conflictDetected && (
        <Alert
          variant="warning"
          title="Xung đột dữ liệu đồng thời (409 Conflict)"
          action={
            <Button
              variant="outline"
              size="xs"
              isLoading={isReloading}
              leftIcon={<RefreshCw className="h-3.5 w-3.5" />}
              onClick={handleReload}
            >
              Tải lại dữ liệu mới nhất
            </Button>
          }
        >
          Kết quả trạm khám đã được người dùng khác cập nhật trước đó (
          <span className="font-mono">rowVersion</span> không còn khớp). Vui lòng tải lại trước
          khi lưu.
        </Alert>
      )}

      {submitError && !conflictDetected && (
        <Alert variant="error" title="Không thể lưu kết quả trạm khám">
          {submitError}
        </Alert>
      )}

      {detail.status === 'EXEMPTED' && (
        <Alert variant="info" title="Trạm khám đã được đánh dấu Miễn khám (EXEMPTED)">
          Lý do miễn khám: <strong>{detail.exemptionReason ?? '—'}</strong>. Bấm{' '}
          <strong>Mở lại trạm</strong> nếu cần nhập kết quả khám thực tế.
        </Alert>
      )}

      {detail.status === 'COMPLETED' && !isAmended && (
        <Alert variant="success" title="Trạm khám đã hoàn tất và khóa chỉnh sửa">
          Ghi nhận bởi <strong>{detail.practitionerName ?? '—'}</strong> lúc{' '}
          <span className="font-mono tabular-nums">{formatDateTime(detail.completedAt)}</span>. Để
          điều chỉnh kết quả, vui lòng bấm <strong>Mở lại trạm</strong>.
        </Alert>
      )}

      {isAdmin && !practitioner && (
        <Alert variant="warning" title="Tài khoản ADMIN chưa gắn hồ sơ bác sĩ (GPHN)">
          Hệ thống áp dụng kiểm tra phân quyền Lớp 2 (GPHN còn hạn &amp; phân công chuyên khoa).
          Để ký hoàn tất trạm khám, hãy đăng nhập tài khoản bác sĩ được phân công chuyên khoa{' '}
          <span className="font-mono">{detail.specialtyCode}</span> (VD:{' '}
          <span className="font-mono">bs.noi01</span>).
        </Alert>
      )}

      {/* Dynamic Clinical Parameters */}
      <Card>
        <CardHeader>
          <div>
            <CardTitle>Biểu mẫu tham số lâm sàng động ({detail.parameters.length})</CardTitle>
            <CardDescription>
              Tự động lọc theo chuyên khoa {detail.specialtyName} và giới tính{' '}
              {PATIENT_GENDER_LABELS[detail.gender]}
            </CardDescription>
          </div>
          {!isStationLocked && (
            <Button
              variant="outline"
              size="xs"
              leftIcon={<Sparkles className="h-3.5 w-3.5 text-[#0F766E]" />}
              onClick={() => setDraft((prev) => applyNormalDefaultsToDraft(detail, prev))}
            >
              Điền nhanh bình thường
            </Button>
          )}
        </CardHeader>
        <CardContent className="space-y-4">
          {detail.parameters.length === 0 ? (
            <p className="text-xs text-slate-500">
              Chuyên khoa này chưa có tham số động trong phiên bản biểu mẫu{' '}
              <span className="font-mono">{detail.templateFormCode}</span>. Bác sĩ có thể nhập trực
              tiếp kết luận chuyên khoa bên dưới.
            </p>
          ) : (
            groupedParameters.map(([groupName, params]) => (
              <div key={groupName} className="space-y-2">
                {groupedParameters.length > 1 && (
                  <p className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
                    {groupName}
                  </p>
                )}
                <div className="space-y-2">
                  {params.map((param) => (
                    <DynamicParameterField
                      key={param.parameterDefId}
                      param={param}
                      patientGender={detail.gender}
                      disabled={isStationLocked}
                      value={
                        draft.observations[param.parameterDefId] ??
                        createInitialParameterDraft(param)
                      }
                      onChange={(nextVal) => updateParameter(param.parameterDefId, nextVal)}
                    />
                  ))}
                </div>
              </div>
            ))
          )}
        </CardContent>
      </Card>

      {/* Conclusion & Classification */}
      <Card>
        <CardHeader>
          <div>
            <CardTitle>Kết luận &amp; Phân loại chuyên khoa</CardTitle>
            <CardDescription>
              {isOnDemand
                ? 'Hồ sơ Khám theo yêu cầu (ON_DEMAND) không xếp phân loại tổng hợp Loại I–V.'
                : 'Bắt buộc nhập kết luận chuyên khoa và chọn phân loại sức khỏe Loại I–V khi hoàn tất.'}
            </CardDescription>
          </div>
        </CardHeader>
        <CardContent className="space-y-4">
          <div className="space-y-1">
            <label
              htmlFor="station-conclusion"
              className="block text-xs font-semibold text-slate-700"
            >
              Kết luận chuyên khoa <span className="text-red-600">*</span>
            </label>
            <textarea
              id="station-conclusion"
              rows={3}
              disabled={isStationLocked}
              value={draft.specialtyConclusion}
              onChange={(e) =>
                setDraft((prev) => ({ ...prev, specialtyConclusion: e.target.value }))
              }
              placeholder="VD: Chưa phát hiện bệnh lý chuyên khoa / Tăng huyết áp độ I, theo dõi..."
              className="w-full rounded-md border border-[#E2E8F0] bg-white px-3 py-2 text-[13px] text-slate-900 placeholder:text-slate-400 focus:border-[#0F766E] focus:ring-2 focus:ring-[#0F766E]/15 focus:outline-none disabled:bg-slate-100 disabled:text-slate-500"
            />
          </div>

          {isOnDemand ? (
            <Alert variant="info" title="Khám theo yêu cầu (ON_DEMAND)">
              Phân loại chuyên khoa Loại I–V được tự động khóa/ẩn theo quy định nghiệp vụ đối với
              hồ sơ <span className="font-mono">ON_DEMAND</span>.
            </Alert>
          ) : (
            <div className="space-y-1.5">
              <label className="block text-xs font-semibold text-slate-700">
                Phân loại sức khỏe chuyên khoa <span className="text-red-600">*</span>
              </label>
              <div className="grid grid-cols-5 gap-2">
                {HEALTH_CLASSIFICATIONS.map((lvl) => {
                  const selected = draft.specialtyClassification === lvl
                  return (
                    <button
                      key={lvl}
                      type="button"
                      disabled={isStationLocked}
                      onClick={() =>
                        setDraft((prev) => ({ ...prev, specialtyClassification: lvl }))
                      }
                      className={cn(
                        'rounded-md border px-3 py-2 text-center text-xs font-semibold transition-colors disabled:opacity-55',
                        selected
                          ? 'border-[#0F766E] bg-[#F0FDFA] text-[#0F766E]'
                          : 'border-[#E2E8F0] bg-white text-slate-700 hover:bg-slate-50',
                      )}
                    >
                      {HEALTH_CLASSIFICATION_LABELS[lvl]}
                    </button>
                  )
                })}
              </div>
            </div>
          )}

          {isAmended && (
            <div className="space-y-1">
              <label
                htmlFor="station-amend-reason"
                className="block text-xs font-semibold text-slate-700"
              >
                Lý do cập nhật (hồ sơ đang đính chính AMENDED)
              </label>
              <input
                id="station-amend-reason"
                type="text"
                disabled={isStationLocked}
                value={draft.reason}
                onChange={(e) => setDraft((prev) => ({ ...prev, reason: e.target.value }))}
                placeholder="VD: Điều chỉnh kết luận sau khi có kết quả CLS bổ sung..."
                className="h-8.5 w-full rounded-md border border-[#E2E8F0] bg-white px-3 text-[13px] text-slate-900 placeholder:text-slate-400 focus:border-[#0F766E] focus:ring-2 focus:ring-[#0F766E]/15 focus:outline-none"
              />
            </div>
          )}

          {!isStationLocked && (
            <div className="flex flex-wrap items-center justify-end gap-2 border-t border-[#E2E8F0] pt-4">
              <Button
                variant="outline"
                isLoading={examineMutation.isPending}
                leftIcon={<Save className="h-4 w-4" />}
                onClick={() => handleSubmit('IN_PROGRESS')}
              >
                Lưu nháp (IN_PROGRESS)
              </Button>
              <Button
                variant="primary"
                isLoading={examineMutation.isPending}
                leftIcon={<CheckCircle2 className="h-4 w-4" />}
                onClick={() => handleSubmit('COMPLETED')}
              >
                Hoàn tất trạm (COMPLETED)
              </Button>
            </div>
          )}
        </CardContent>
      </Card>

      {/* Modals & Drawers */}
      <MedicalHistoryModal
        isOpen={showHistory}
        onClose={() => setShowHistory(false)}
        caseCode={detail.caseCode}
        patientFullName={detail.patientFullName}
        patientGender={detail.gender}
        medicalHistoryJson={detail.medicalHistoryJson}
      />
      <ExemptStationModal
        isOpen={showExempt}
        onClose={() => setShowExempt(false)}
        station={detail}
        onSuccess={() => {
          void onReloadLatest()
        }}
        onConflictReload={onReloadLatest}
      />
      <ReopenStationModal
        isOpen={showReopen}
        onClose={() => setShowReopen(false)}
        station={detail}
        onSuccess={() => {
          void onReloadLatest()
        }}
        onConflictReload={onReloadLatest}
      />
      <SupplementalOrderDrawer
        isOpen={showSupplemental}
        onClose={() => setShowSupplemental(false)}
        examCaseId={detail.examCaseId}
        caseCode={detail.caseCode}
        patientGender={detail.gender}
        orderedFromStationId={detail.stationId}
        existingStationSpecialtyIds={existingStationSpecialtyIds}
        existingPendingDiagnosticServiceIds={existingPendingDiagnosticServiceIds}
        onOrdered={() => {
          void examCaseQuery.refetch()
          void onReloadLatest()
        }}
      />
    </div>
  )
}

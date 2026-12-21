import {
  ArrowLeft,
  CheckCircle2,
  ChevronDown,
  ChevronRight,
  ClipboardList,
  PlusCircle,
  RefreshCw,
  RotateCcw,
  Save,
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
  STATION_STATUS_LABELS,
  getExamCaseStatusBadgeVariant,
  getStationStatusBadgeVariant,
  type HealthClassification,
} from '../../shared/constants/domain'
import { cn } from '../../shared/utils/cn'
import { calculateAgeYears } from '../../shared/utils/format'
import { useExamCaseDetailQuery } from '../reception/hooks'
import { DynamicParameterField } from './components/DynamicParameterField'
import { MedicalHistoryModal } from './components/MedicalHistoryModal'
import { ReopenStationModal } from './components/ReopenStationModal'
import { SupplementalOrderDrawer } from './components/SupplementalOrderDrawer'
import {
  useBatchExamineInternalMedicineMutation,
  useInternalMedicineStationsQueries,
} from './hooks'
import {
  applyNormalDefaultsToDraft,
  buildObservationInput,
  createInitialParameterDraft,
  createInitialStationDraft,
  validateStationDraftBeforeSubmit,
} from './schemas'
import type {
  ClinicalStationDetailDto,
  InternalMedicineStationExamineItem,
  ParameterDraftValue,
  StationDraftState,
} from './types'

type ViewMode = 'TABS' | 'ACCORDION'

export function InternalMedicineBatchPage() {
  const { caseId } = useParams<{ caseId: string }>()
  const examCaseQuery = useExamCaseDetailQuery(caseId)

  const noiStationIds = useMemo(() => {
    const stations = examCaseQuery.data?.stations ?? []
    return stations
      .filter((s) => s.specialtyCode.startsWith('NOI_'))
      .sort((a, b) => a.specialtyName.localeCompare(b.specialtyName, 'vi'))
      .map((s) => s.id)
  }, [examCaseQuery.data?.stations])

  const stationQueries = useInternalMedicineStationsQueries(caseId, noiStationIds)

  const isLoading =
    examCaseQuery.isLoading ||
    (noiStationIds.length > 0 && stationQueries.some((q) => q.isLoading))

  const hasError =
    examCaseQuery.isError || stationQueries.some((q) => q.isError)

  const stationDetails = useMemo(
    () =>
      stationQueries
        .map((q) => q.data)
        .filter((d): d is ClinicalStationDetailDto => d !== undefined)
        .sort((a, b) => a.specialtyName.localeCompare(b.specialtyName, 'vi')),
    [stationQueries],
  )

  const versionKey = useMemo(
    () => stationDetails.map((d) => `${d.stationId}:${d.rowVersion}:${d.status}`).join('|'),
    [stationDetails],
  )

  const reloadAll = async () => {
    await Promise.all([
      examCaseQuery.refetch(),
      ...stationQueries.map((q) => q.refetch()),
    ])
  }

  if (isLoading) {
    return <PageLoader message="Đang tải các mục con Nội khoa (a–h)..." />
  }

  if (hasError || !examCaseQuery.data) {
    return (
      <div className="space-y-3">
        <Link
          to="/clinical-stations"
          className="inline-flex items-center gap-1 text-xs font-medium text-slate-500 hover:text-[#0F766E]"
        >
          <ArrowLeft className="h-3.5 w-3.5" />
          Quay lại Hàng đợi chuyên khoa
        </Link>
        <Alert variant="error" title="Không tải được dữ liệu khám gom Nội khoa">
          {extractApiErrorMessage(examCaseQuery.error)}
        </Alert>
      </div>
    )
  }

  if (stationDetails.length === 0) {
    return (
      <div className="space-y-3">
        <Link
          to="/clinical-stations"
          className="inline-flex items-center gap-1 text-xs font-medium text-slate-500 hover:text-[#0F766E]"
        >
          <ArrowLeft className="h-3.5 w-3.5" />
          Quay lại Hàng đợi chuyên khoa
        </Link>
        <Alert variant="info" title="Hồ sơ không có mục con Nội khoa">
          Hồ sơ <span className="font-mono">{examCaseQuery.data.caseCode}</span> không chứa trạm
          khám nào thuộc nhóm khoa cha <span className="font-mono">NOI</span>.
        </Alert>
      </div>
    )
  }

  const existingStationSpecialtyIds = examCaseQuery.data.stations.map((s) => s.specialtyId)
  const existingPendingDiagnosticServiceIds = examCaseQuery.data.diagnosticOrders
    .filter((o) => o.status === 'ORDERED')
    .map((o) => o.diagnosticServiceId)

  return (
    <InternalMedicineBatchInner
      key={versionKey}
      stations={stationDetails}
      existingStationSpecialtyIds={existingStationSpecialtyIds}
      existingPendingDiagnosticServiceIds={existingPendingDiagnosticServiceIds}
      onReloadAll={reloadAll}
    />
  )
}

function InternalMedicineBatchInner({
  stations,
  existingStationSpecialtyIds,
  existingPendingDiagnosticServiceIds,
  onReloadAll,
}: {
  stations: readonly ClinicalStationDetailDto[]
  existingStationSpecialtyIds: readonly string[]
  existingPendingDiagnosticServiceIds: readonly string[]
  onReloadAll: () => Promise<void>
}) {
  const { isAdmin, practitioner } = useAuth()
  const toast = useToast()
  const batchMutation = useBatchExamineInternalMedicineMutation()

  const first = stations[0]
  const isAmended = first.caseStatus === 'AMENDED'
  const isOnDemand = first.purposeType === 'ON_DEMAND'
  const isCaseEditable =
    first.caseStatus === 'IN_PROGRESS' ||
    first.caseStatus === 'READY_FOR_CONCLUSION' ||
    isAmended

  const [viewMode, setViewMode] = useState<ViewMode>('TABS')
  const [activeStationId, setActiveStationId] = useState<string>(first.stationId)
  const [expandedIds, setExpandedIds] = useState<string[]>(() =>
    stations.filter((s) => s.status !== 'COMPLETED').map((s) => s.stationId).slice(0, 2),
  )

  const [drafts, setDrafts] = useState<Record<string, StationDraftState>>(() => {
    const init: Record<string, StationDraftState> = {}
    for (const s of stations) {
      init[s.stationId] = createInitialStationDraft(s)
    }
    return init
  })

  const [batchReason, setBatchReason] = useState('')
  const [submitError, setSubmitError] = useState<string | null>(null)
  const [conflictDetected, setConflictDetected] = useState(false)
  const [isReloading, setIsReloading] = useState(false)

  const [showHistory, setShowHistory] = useState(false)
  const [showSupplemental, setShowSupplemental] = useState(false)
  const [reopeningStation, setReopeningStation] = useState<ClinicalStationDetailDto | null>(null)

  const editableStations = useMemo(
    () =>
      stations.filter(
        (s) =>
          isCaseEditable &&
          s.status !== 'EXEMPTED' &&
          (s.status !== 'COMPLETED' || isAmended),
      ),
    [stations, isCaseEditable, isAmended],
  )

  const completedCount = stations.filter(
    (s) => s.status === 'COMPLETED' || s.status === 'EXEMPTED',
  ).length
  const age = calculateAgeYears(first.dateOfBirth)
  const v = first.vitalSigns

  const updateStationDraft = (
    stationId: string,
    updater: (prev: StationDraftState) => StationDraftState,
  ) => {
    setDrafts((prev) => ({
      ...prev,
      [stationId]: updater(prev[stationId]),
    }))
  }

  const updateStationParam = (
    stationId: string,
    paramId: string,
    nextValue: ParameterDraftValue,
  ) => {
    updateStationDraft(stationId, (prev) => ({
      ...prev,
      observations: {
        ...prev.observations,
        [paramId]: nextValue,
      },
    }))
  }

  const handleFillAllNormal = () => {
    setDrafts((prev) => {
      const next = { ...prev }
      for (const s of editableStations) {
        next[s.stationId] = applyNormalDefaultsToDraft(s, next[s.stationId])
      }
      return next
    })
    toast.info(`Đã điền mặc định "Bình thường" cho ${editableStations.length} mục Nội khoa đang mở.`)
  }

  const handleReload = async () => {
    setIsReloading(true)
    setSubmitError(null)
    setConflictDetected(false)
    try {
      await onReloadAll()
      toast.info('Đã tải lại toàn bộ dữ liệu các mục Nội khoa mới nhất.')
    } finally {
      setIsReloading(false)
    }
  }

  const handleBatchSubmit = async (targetStatus: 'IN_PROGRESS' | 'COMPLETED') => {
    setSubmitError(null)
    setConflictDetected(false)

    if (editableStations.length === 0) {
      setSubmitError(
        'Tất cả các mục Nội khoa đều đã hoàn tất hoặc bị khóa. Bấm "Mở lại" ở từng mục nếu cần sửa.',
      )
      return
    }

    const items: InternalMedicineStationExamineItem[] = []
    for (const st of editableStations) {
      const stDraft = drafts[st.stationId]
      const validationErr = validateStationDraftBeforeSubmit(st, stDraft, targetStatus)
      if (validationErr) {
        setActiveStationId(st.stationId)
        setExpandedIds((prev) => (prev.includes(st.stationId) ? prev : [...prev, st.stationId]))
        setSubmitError(`[${st.specialtyName}] ${validationErr}`)
        return
      }

      items.push({
        stationId: st.stationId,
        targetStatus,
        specialtyConclusion:
          stDraft.specialtyConclusion.trim() === '' ? null : stDraft.specialtyConclusion.trim(),
        specialtyClassification: isOnDemand ? null : stDraft.specialtyClassification,
        observations: st.parameters.map((p) => {
          const pDraft = stDraft.observations[p.parameterDefId] ?? createInitialParameterDraft(p)
          return buildObservationInput(p, pDraft, st.gender)
        }),
        rowVersion: st.rowVersion,
      })
    }

    try {
      const updated = await batchMutation.mutateAsync({
        caseId: first.examCaseId,
        payload: {
          items,
          reason: batchReason.trim() === '' ? null : batchReason.trim(),
        },
      })
      toast.success(
        targetStatus === 'COMPLETED'
          ? `Đã hoàn tất & ký gom ${updated.length} mục Nội khoa trong 1 giao dịch.`
          : `Đã lưu nháp gom ${updated.length} mục Nội khoa.`,
      )
      await onReloadAll()
    } catch (err: unknown) {
      if (isConcurrencyConflictError(err)) {
        setConflictDetected(true)
      }
      setSubmitError(extractApiErrorMessage(err, 'Không thể lưu/ký gom các mục Nội khoa.'))
    }
  }

  const renderStationEditor = (st: ClinicalStationDetailDto) => {
    const stDraft = drafts[st.stationId]
    const isLocked =
      !isCaseEditable || st.status === 'EXEMPTED' || (st.status === 'COMPLETED' && !isAmended)

    return (
      <div className="space-y-3">
        <div className="flex flex-wrap items-center justify-between gap-2 rounded-md border border-[#E2E8F0] bg-[#FAFBFC] px-3.5 py-2">
          <div className="flex flex-wrap items-center gap-2">
            <span className="font-mono text-xs font-semibold text-slate-900">
              {st.specialtyCode}
            </span>
            <span className="text-[13px] font-semibold text-slate-800">{st.specialtyName}</span>
            <Badge variant={getStationStatusBadgeVariant(st.status)} withDot>
              {STATION_STATUS_LABELS[st.status]}
            </Badge>
            <span className="font-mono text-[11px] text-slate-400">v{st.rowVersion}</span>
          </div>

          <div className="flex items-center gap-1.5">
            {!isLocked && (
              <Button
                variant="outline"
                size="xs"
                leftIcon={<Sparkles className="h-3 w-3 text-[#0F766E]" />}
                onClick={() =>
                  updateStationDraft(st.stationId, (prev) => applyNormalDefaultsToDraft(st, prev))
                }
              >
                Điền nhanh Bình thường (Loại I)
              </Button>
            )}
            {st.status === 'COMPLETED' && !isAmended && isCaseEditable && (
              <Button
                variant="outline"
                size="xs"
                leftIcon={<RotateCcw className="h-3 w-3" />}
                onClick={() => setReopeningStation(st)}
              >
                Mở lại mục này
              </Button>
            )}
          </div>
        </div>

        {/* Dynamic Parameter Fields */}
        <div className="space-y-2">
          {st.parameters.map((param) => (
            <DynamicParameterField
              key={param.parameterDefId}
              param={param}
              patientGender={st.gender}
              disabled={isLocked}
              value={
                stDraft.observations[param.parameterDefId] ?? createInitialParameterDraft(param)
              }
              onChange={(nextVal) =>
                updateStationParam(st.stationId, param.parameterDefId, nextVal)
              }
            />
          ))}
        </div>

        {/* Conclusion & Classification */}
        <div className="grid grid-cols-1 gap-3 rounded-md border border-[#E2E8F0] bg-[#FAFBFC] p-3 lg:grid-cols-12">
          <div className={cn(isOnDemand ? 'lg:col-span-12' : 'lg:col-span-7', 'space-y-1')}>
            <label
              htmlFor={`noi-conclusion-${st.stationId}`}
              className="block text-xs font-semibold text-slate-700"
            >
              Kết luận {st.specialtyName} <span className="text-red-600">*</span>
            </label>
            <textarea
              id={`noi-conclusion-${st.stationId}`}
              rows={2}
              disabled={isLocked}
              value={stDraft.specialtyConclusion}
              onChange={(e) =>
                updateStationDraft(st.stationId, (prev) => ({
                  ...prev,
                  specialtyConclusion: e.target.value,
                }))
              }
              placeholder="VD: Bình thường"
              className="w-full rounded-md border border-[#E2E8F0] bg-white px-3 py-1.5 text-[13px] text-slate-900 placeholder:text-slate-400 focus:border-[#0F766E] focus:ring-2 focus:ring-[#0F766E]/15 focus:outline-none disabled:bg-slate-100 disabled:text-slate-500"
            />
          </div>

          {!isOnDemand && (
            <div className="space-y-1 lg:col-span-5">
              <label className="block text-xs font-semibold text-slate-700">
                Phân loại <span className="text-red-600">*</span>
              </label>
              <div className="grid grid-cols-5 gap-1">
                {HEALTH_CLASSIFICATIONS.map((lvl) => {
                  const selected = stDraft.specialtyClassification === lvl
                  return (
                    <button
                      key={lvl}
                      type="button"
                      disabled={isLocked}
                      onClick={() =>
                        updateStationDraft(st.stationId, (prev) => ({
                          ...prev,
                          specialtyClassification: lvl,
                        }))
                      }
                      className={cn(
                        'rounded-md border px-1 py-2 text-center text-[11.5px] font-semibold transition-colors disabled:opacity-55',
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
        </div>
      </div>
    )
  }

  const activeStation = stations.find((s) => s.stationId === activeStationId) ?? first

  return (
    <div className="space-y-4">
      {/* Header */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <Link
            to="/clinical-stations"
            className="inline-flex items-center gap-1 text-xs font-medium text-slate-500 transition-colors hover:text-[#0F766E]"
          >
            <ArrowLeft className="h-3.5 w-3.5" />
            Quay lại Hàng đợi chuyên khoa
          </Link>
          <div className="mt-1 flex flex-wrap items-center gap-2.5">
            <h1 className="text-xl font-bold tracking-tight text-slate-900">
              Khám gom Nội khoa (a–h)
            </h1>
            <span className="font-mono text-sm font-semibold text-slate-600">{first.caseCode}</span>
            <Badge variant={getExamCaseStatusBadgeVariant(first.caseStatus)} withDot>
              {EXAM_CASE_STATUS_LABELS[first.caseStatus]}
            </Badge>
          </div>
          <p className="mt-0.5 text-xs text-slate-500">
            Ký gom nhiều mục con thuộc nhóm khoa cha <span className="font-mono">NOI</span> trong
            cùng 1 giao dịch nguyên tử (POST batch-examine).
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
        </div>
      </div>

      {/* Summary Strip */}
      <div className="grid grid-cols-1 divide-y divide-[#E2E8F0] rounded-md border border-[#E2E8F0] bg-white md:grid-cols-2 md:divide-y-0 xl:grid-cols-4 xl:divide-x">
        <div className="px-4 py-3">
          <p className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            Người khám
          </p>
          <p className="mt-1 truncate text-[14px] font-semibold text-slate-900">
            {first.patientFullName}
          </p>
          <p className="font-mono text-[11.5px] text-slate-500 tabular-nums">
            {PATIENT_GENDER_LABELS[first.gender]}
            {age !== null ? ` · ${age}t` : ''} · {first.citizenId}
          </p>
        </div>

        <div className="px-4 py-3">
          <p className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            Sinh hiệu
          </p>
          {v ? (
            <>
              <p className="mt-1 font-mono text-[13px] font-semibold text-slate-900 tabular-nums">
                HA {v.systolicBp ?? '—'}/{v.diastolicBp ?? '—'} · Mạch {v.pulseRate ?? '—'}
              </p>
              <p className="font-mono text-[11.5px] text-slate-500 tabular-nums">
                BMI {v.bmi !== null ? v.bmi.toFixed(1) : '—'} · {v.heightCm ?? '—'}cm/{v.weightKg ?? '—'}kg
              </p>
            </>
          ) : (
            <p className="mt-1 text-xs text-slate-400">Chưa đo sinh hiệu</p>
          )}
        </div>

        <div className="px-4 py-3">
          <p className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            Tiến độ nhóm Nội khoa
          </p>
          <p className="mt-1 font-mono text-[15px] font-semibold text-slate-900 tabular-nums">
            {completedCount} / {stations.length} mục xong
          </p>
          <p className="text-[11.5px] text-slate-500 tabular-nums">
            {editableStations.length} mục đang mở có thể ký gom
          </p>
        </div>

        <div className="px-4 py-3">
          <p className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            Mục đích khám
          </p>
          <p className="mt-1 truncate text-[13px] font-semibold text-slate-900">
            {EXAM_PURPOSE_LABELS[first.purposeType]}
          </p>
          <p className="font-mono text-[11.5px] text-slate-500">{first.templateFormCode}</p>
        </div>
      </div>

      {/* Banners */}
      {isAdmin && !practitioner && (
        <Alert variant="warning" title="Tài khoản ADMIN chưa gắn GPHN chuyên khoa NOI">
          Để ký gom 8 mục Nội khoa qua lớp bảo vệ GPHN, vui lòng đăng nhập tài khoản bác sĩ được
          phân công khoa cha <span className="font-mono">NOI</span> (VD:{' '}
          <span className="font-mono">bs.noi01</span>).
        </Alert>
      )}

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
          Một hoặc nhiều mục con Nội khoa đã được cập nhật bởi phiên làm việc khác. Vui lòng tải
          lại dữ liệu mới nhất trước khi ký gom.
        </Alert>
      )}

      {submitError && !conflictDetected && (
        <Alert variant="error" title="Không thể lưu/ký gom Nội khoa">
          {submitError}
        </Alert>
      )}

      {/* Mode Switch + Quick Fill */}
      <div className="flex flex-wrap items-center justify-between gap-2 rounded-md border border-[#E2E8F0] bg-white px-3.5 py-2">
        <div className="inline-flex rounded-md border border-[#E2E8F0] bg-[#FAFBFC] p-0.5">
          {(
            [
              { key: 'TABS', label: 'Chế độ Tab từng mục (a–h)' },
              { key: 'ACCORDION', label: 'Chế độ Accordion gộp dọc' },
            ] as const
          ).map((m) => (
            <button
              key={m.key}
              type="button"
              onClick={() => setViewMode(m.key)}
              className={cn(
                'rounded-sm px-3 py-1 text-xs font-medium transition-colors',
                viewMode === m.key
                  ? 'border border-[#E2E8F0] bg-white font-semibold text-[#0F766E]'
                  : 'border border-transparent text-slate-600 hover:text-slate-900',
              )}
            >
              {m.label}
            </button>
          ))}
        </div>

        {editableStations.length > 0 && (
          <Button
            variant="outline"
            size="xs"
            leftIcon={<Sparkles className="h-3.5 w-3.5 text-[#0F766E]" />}
            onClick={handleFillAllNormal}
          >
            Điền nhanh Bình thường cho {editableStations.length} mục đang mở
          </Button>
        )}
      </div>

      {/* Editor Area */}
      {viewMode === 'TABS' ? (
        <Card>
          <div className="flex flex-wrap gap-1 border-b border-[#E2E8F0] bg-[#FAFBFC] px-3 py-2">
            {stations.map((st) => {
              const active = st.stationId === activeStation.stationId
              const dotClass =
                st.status === 'COMPLETED'
                  ? 'bg-emerald-500'
                  : st.status === 'IN_PROGRESS'
                    ? 'bg-[#0F766E]'
                    : st.status === 'EXEMPTED'
                      ? 'bg-slate-400'
                      : 'bg-amber-500'

              return (
                <button
                  key={st.stationId}
                  type="button"
                  onClick={() => setActiveStationId(st.stationId)}
                  className={cn(
                    'inline-flex items-center gap-1.5 rounded-md border px-2.5 py-1.5 text-xs transition-colors',
                    active
                      ? 'border-[#0F766E] bg-white font-semibold text-[#0F766E]'
                      : 'border-[#E2E8F0] bg-white/70 font-medium text-slate-600 hover:text-slate-900',
                  )}
                >
                  <span aria-hidden="true" className={cn('h-1.5 w-1.5 rounded-full', dotClass)} />
                  <span>{st.specialtyName}</span>
                </button>
              )
            })}
          </div>
          <CardContent>{renderStationEditor(activeStation)}</CardContent>
        </Card>
      ) : (
        <div className="space-y-2.5">
          {stations.map((st) => {
            const expanded = expandedIds.includes(st.stationId)
            return (
              <Card key={st.stationId}>
                <button
                  type="button"
                  onClick={() =>
                    setExpandedIds((prev) =>
                      prev.includes(st.stationId)
                        ? prev.filter((id) => id !== st.stationId)
                        : [...prev, st.stationId],
                    )
                  }
                  className="flex w-full items-center justify-between gap-2 px-4 py-3 text-left hover:bg-slate-50/70"
                >
                  <div className="flex flex-wrap items-center gap-2">
                    {expanded ? (
                      <ChevronDown className="h-4 w-4 text-slate-400" />
                    ) : (
                      <ChevronRight className="h-4 w-4 text-slate-400" />
                    )}
                    <span className="text-[13.5px] font-semibold text-slate-900">
                      {st.specialtyName}
                    </span>
                    <span className="font-mono text-[11px] text-slate-400">{st.specialtyCode}</span>
                    <Badge variant={getStationStatusBadgeVariant(st.status)} withDot>
                      {STATION_STATUS_LABELS[st.status]}
                    </Badge>
                  </div>
                  <span className="font-mono text-xs text-slate-500">
                    {st.specialtyClassification
                      ? HEALTH_CLASSIFICATION_LABELS[st.specialtyClassification as HealthClassification]
                      : 'Chưa PL'}
                  </span>
                </button>
                {expanded && (
                  <CardContent className="border-t border-[#E2E8F0]">
                    {renderStationEditor(st)}
                  </CardContent>
                )}
              </Card>
            )
          })}
        </div>
      )}

      {/* Batch Action Footer */}
      <Card>
        <CardHeader>
          <div>
            <CardTitle>Xác nhận Lưu / Hoàn tất gom Nội khoa</CardTitle>
            <p className="mt-0.5 text-xs text-slate-500">
              Hệ thống sẽ gửi {editableStations.length} mục đang mở (bỏ qua các mục đã hoàn tất
              hoặc miễn khám) trong 1 giao dịch nguyên tử.
            </p>
          </div>
        </CardHeader>
        <CardContent className="space-y-3">
          {isAmended && (
            <input
              type="text"
              value={batchReason}
              onChange={(e) => setBatchReason(e.target.value)}
              placeholder="Lý do cập nhật gom (hồ sơ đang đính chính AMENDED)..."
              className="h-8.5 w-full rounded-md border border-[#E2E8F0] bg-white px-3 text-[13px] text-slate-900 placeholder:text-slate-400 focus:border-[#0F766E] focus:ring-2 focus:ring-[#0F766E]/15 focus:outline-none"
            />
          )}
          <div className="flex flex-wrap items-center justify-end gap-2">
            <Button
              variant="outline"
              disabled={editableStations.length === 0}
              isLoading={batchMutation.isPending}
              leftIcon={<Save className="h-4 w-4" />}
              onClick={() => handleBatchSubmit('IN_PROGRESS')}
            >
              Lưu nháp gom ({editableStations.length} mục)
            </Button>
            <Button
              variant="primary"
              disabled={editableStations.length === 0}
              isLoading={batchMutation.isPending}
              leftIcon={<CheckCircle2 className="h-4 w-4" />}
              onClick={() => handleBatchSubmit('COMPLETED')}
            >
              Hoàn tất &amp; Ký gom Nội khoa ({editableStations.length} mục)
            </Button>
          </div>
        </CardContent>
      </Card>

      <MedicalHistoryModal
        isOpen={showHistory}
        onClose={() => setShowHistory(false)}
        caseCode={first.caseCode}
        patientFullName={first.patientFullName}
        patientGender={first.gender}
        medicalHistoryJson={first.medicalHistoryJson}
      />

      {reopeningStation && (
        <ReopenStationModal
          isOpen
          onClose={() => setReopeningStation(null)}
          station={reopeningStation}
          onSuccess={() => {
            void onReloadAll()
          }}
          onConflictReload={onReloadAll}
        />
      )}

      <SupplementalOrderDrawer
        isOpen={showSupplemental}
        onClose={() => setShowSupplemental(false)}
        examCaseId={first.examCaseId}
        caseCode={first.caseCode}
        patientGender={first.gender}
        existingStationSpecialtyIds={existingStationSpecialtyIds}
        existingPendingDiagnosticServiceIds={existingPendingDiagnosticServiceIds}
        onOrdered={() => {
          void onReloadAll()
        }}
      />
    </div>
  )
}

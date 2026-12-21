import { zodResolver } from '@hookform/resolvers/zod'
import { useQueryClient } from '@tanstack/react-query'
import { RefreshCw, Save } from 'lucide-react'
import { useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { useAuth } from '../../../app/useAuth'
import {
  extractApiErrorMessage,
  isConcurrencyConflictError,
} from '../../../shared/api/problemDetails'
import {
  Alert,
  Badge,
  Button,
  Input,
  Modal,
  Select,
  useToast,
} from '../../../shared/components/ui'
import {
  CLINICAL_ABNORMAL_FLAG_LABELS,
  EXAM_CASE_STATUS_LABELS,
  HEALTH_CLASSIFICATIONS,
  HEALTH_CLASSIFICATION_LABELS,
  PATIENT_GENDER_LABELS,
  getAbnormalFlagBadgeVariant,
  getExamCaseStatusBadgeVariant,
} from '../../../shared/constants/domain'
import { cn } from '../../../shared/utils/cn'
import { calculateAgeYears, formatDate, formatDateTime } from '../../../shared/utils/format'
import { usePractitionersQuery } from '../../iam/hooks'
import { getCaseVitalSignsApi } from '../api'
import { useUpsertVitalSignsMutation, vitalsKeys } from '../hooks'
import {
  calculateLiveBmi,
  getBloodPressureFlag,
  getPulseFlag,
  getTemperatureFlag,
  toNullableFiniteNumber,
  upsertVitalSignsSchema,
  type UpsertVitalSignsFormValues,
} from '../schemas'
import type { VitalSignsDto, VitalSignsQueueItemDto } from '../types'

export interface VitalSignsDrawerProps {
  queueItem: VitalSignsQueueItemDto | null
  onClose: () => void
}

export function VitalSignsDrawer({ queueItem, onClose }: VitalSignsDrawerProps) {
  if (!queueItem) {
    return null
  }

  return (
    <VitalSignsDrawerInner
      key={`${queueItem.examCaseId}-${queueItem.vitalSigns?.rowVersion ?? 0}`}
      queueItem={queueItem}
      onClose={onClose}
    />
  )
}

function toFormValues(vitals: VitalSignsDto | null): UpsertVitalSignsFormValues {
  const cls = vitals?.physicalClassification
  const clsStr =
    cls === 1 || cls === 2 || cls === 3 || cls === 4 || cls === 5
      ? (String(cls) as '1' | '2' | '3' | '4' | '5')
      : ''

  return {
    heightCm: vitals?.heightCm !== null && vitals?.heightCm !== undefined ? String(vitals.heightCm) : '',
    weightKg: vitals?.weightKg !== null && vitals?.weightKg !== undefined ? String(vitals.weightKg) : '',
    pulseRate: vitals?.pulseRate !== null && vitals?.pulseRate !== undefined ? String(vitals.pulseRate) : '',
    systolicBp: vitals?.systolicBp !== null && vitals?.systolicBp !== undefined ? String(vitals.systolicBp) : '',
    diastolicBp: vitals?.diastolicBp !== null && vitals?.diastolicBp !== undefined ? String(vitals.diastolicBp) : '',
    respiratoryRate:
      vitals?.respiratoryRate !== null && vitals?.respiratoryRate !== undefined
        ? String(vitals.respiratoryRate)
        : '',
    temperatureC:
      vitals?.temperatureC !== null && vitals?.temperatureC !== undefined
        ? String(vitals.temperatureC)
        : '',
    physicalClassification: clsStr,
    practitionerId: '',
    reason: '',
  }
}

function VitalSignsDrawerInner({
  queueItem,
  onClose,
}: {
  queueItem: VitalSignsQueueItemDto
  onClose: () => void
}) {
  const { isAdmin, practitioner } = useAuth()
  const toast = useToast()
  const qc = useQueryClient()
  const upsertMutation = useUpsertVitalSignsMutation()

  const needsAdminPractitionerPick = isAdmin && !practitioner
  const practitionersQuery = usePractitionersQuery(
    { activeOnly: true },
    needsAdminPractitionerPick,
  )

  const [currentVitals, setCurrentVitals] = useState<VitalSignsDto | null>(queueItem.vitalSigns)
  const [submitError, setSubmitError] = useState<string | null>(null)
  const [conflictDetected, setConflictDetected] = useState(false)
  const [isReloadingLatest, setIsReloadingLatest] = useState(false)

  const {
    register,
    handleSubmit,
    control,
    reset,
    setValue,
    formState: { errors },
  } = useForm<UpsertVitalSignsFormValues>({
    resolver: zodResolver(upsertVitalSignsSchema),
    defaultValues: toFormValues(queueItem.vitalSigns),
  })

  const watchedHeight = useWatch({ control, name: 'heightCm' })
  const watchedWeight = useWatch({ control, name: 'weightKg' })
  const watchedSys = useWatch({ control, name: 'systolicBp' })
  const watchedDia = useWatch({ control, name: 'diastolicBp' })
  const watchedPulse = useWatch({ control, name: 'pulseRate' })
  const watchedTemp = useWatch({ control, name: 'temperatureC' })
  const watchedClass = useWatch({ control, name: 'physicalClassification' })

  const liveBmi = calculateLiveBmi(
    toNullableFiniteNumber(watchedHeight ?? ''),
    toNullableFiniteNumber(watchedWeight ?? ''),
  )
  const bpFlag = getBloodPressureFlag(
    toNullableFiniteNumber(watchedSys ?? ''),
    toNullableFiniteNumber(watchedDia ?? ''),
  )
  const pulseFlag = getPulseFlag(toNullableFiniteNumber(watchedPulse ?? ''))
  const tempFlag = getTemperatureFlag(toNullableFiniteNumber(watchedTemp ?? ''))

  const age = calculateAgeYears(queueItem.dateOfBirth)
  const isUpdate = currentVitals !== null
  const isAmended = queueItem.caseStatus === 'AMENDED'

  const handleReloadLatest = async () => {
    setIsReloadingLatest(true)
    setSubmitError(null)
    try {
      const latest = await getCaseVitalSignsApi(queueItem.examCaseId)
      setCurrentVitals(latest)
      reset(toFormValues(latest))
      setConflictDetected(false)
      await qc.invalidateQueries({ queryKey: vitalsKeys.all })
      toast.info(`Đã tải dữ liệu sinh hiệu mới nhất (v${latest.rowVersion}).`)
    } catch (err: unknown) {
      setSubmitError(
        extractApiErrorMessage(err, 'Không thể tải lại dữ liệu sinh hiệu mới nhất.'),
      )
    } finally {
      setIsReloadingLatest(false)
    }
  }

  const onSubmit = async (values: UpsertVitalSignsFormValues) => {
    setSubmitError(null)
    setConflictDetected(false)

    if (needsAdminPractitionerPick && !values.practitionerId) {
      setSubmitError('Tài khoản ADMIN không gắn GPHN — vui lòng chọn nhân sự y tế thực hiện.')
      return
    }

    try {
      const saved = await upsertMutation.mutateAsync({
        caseId: queueItem.examCaseId,
        payload: {
          heightCm: toNullableFiniteNumber(values.heightCm),
          weightKg: toNullableFiniteNumber(values.weightKg),
          pulseRate: toNullableFiniteNumber(values.pulseRate),
          systolicBp: toNullableFiniteNumber(values.systolicBp),
          diastolicBp: toNullableFiniteNumber(values.diastolicBp),
          respiratoryRate: toNullableFiniteNumber(values.respiratoryRate),
          temperatureC: toNullableFiniteNumber(values.temperatureC),
          physicalClassification: values.physicalClassification
            ? Number(values.physicalClassification)
            : null,
          practitionerId: needsAdminPractitionerPick ? values.practitionerId : null,
          rowVersion: currentVitals ? currentVitals.rowVersion : null,
          reason: values.reason.trim() === '' ? null : values.reason.trim(),
        },
      })

      setCurrentVitals(saved)
      const bmiText = saved.bmi !== null ? ` · BMI ${saved.bmi.toFixed(1)}` : ''
      toast.success(
        `Đã ${isUpdate ? 'cập nhật' : 'ghi nhận'} sinh hiệu hồ sơ ${queueItem.caseCode}${bmiText}.`,
      )
      onClose()
    } catch (err: unknown) {
      if (isConcurrencyConflictError(err)) {
        setConflictDetected(true)
      }
      setSubmitError(extractApiErrorMessage(err, 'Không thể lưu chỉ số thể lực và sinh hiệu.'))
    }
  }

  return (
    <Modal
      isOpen
      variant="drawer"
      size="lg"
      onClose={onClose}
      title={isUpdate ? 'Cập nhật Thể lực & Sinh hiệu' : 'Đo Thể lực & Sinh hiệu'}
      description={`Hồ sơ ${queueItem.caseCode} · ${queueItem.patientFullName}`}
      preventClose={upsertMutation.isPending}
      footer={
        <>
          <Button variant="outline" onClick={onClose} disabled={upsertMutation.isPending}>
            Đóng
          </Button>
          <Button
            type="submit"
            form="vital-signs-form"
            variant="primary"
            isLoading={upsertMutation.isPending}
            leftIcon={<Save className="h-4 w-4" />}
          >
            {isUpdate ? 'Lưu cập nhật sinh hiệu' : 'Lưu kết quả đo'}
          </Button>
        </>
      }
    >
      <div className="space-y-4">
        {/* Patient Compact Summary */}
        <div className="grid grid-cols-2 divide-x divide-[#E2E8F0] rounded-md border border-[#E2E8F0] bg-[#FAFBFC] text-xs">
          <div className="space-y-1 px-3.5 py-2.5">
            <div className="flex flex-wrap items-center gap-1.5">
              <span className="font-mono font-semibold text-slate-900">{queueItem.caseCode}</span>
              <Badge variant={getExamCaseStatusBadgeVariant(queueItem.caseStatus)} withDot>
                {EXAM_CASE_STATUS_LABELS[queueItem.caseStatus]}
              </Badge>
            </div>
            <p className="font-semibold text-slate-900">{queueItem.patientFullName}</p>
            <p className="font-mono text-[11px] text-slate-500 tabular-nums">
              {PATIENT_GENDER_LABELS[queueItem.gender]}
              {age !== null ? ` · ${age} tuổi` : ''} · {formatDate(queueItem.dateOfBirth)}
            </p>
          </div>
          <div className="space-y-1 px-3.5 py-2.5">
            <p className="text-slate-500">CCCD / Định danh</p>
            <p className="font-mono font-medium text-slate-900 tabular-nums">
              {queueItem.citizenId}
            </p>
            <p className="truncate font-mono text-[11px] text-slate-500 tabular-nums">
              {currentVitals
                ? `Phiên bản: v${currentVitals.rowVersion} · ${formatDateTime(currentVitals.updatedAt)}`
                : 'Chưa có bản ghi sinh hiệu'}
            </p>
          </div>
        </div>

        {/* 409 Conflict Banner */}
        {conflictDetected && (
          <Alert
            variant="warning"
            title="Xung đột dữ liệu đồng thời (409 Conflict)"
            action={
              <Button
                variant="outline"
                size="xs"
                isLoading={isReloadingLatest}
                leftIcon={<RefreshCw className="h-3.5 w-3.5" />}
                onClick={handleReloadLatest}
              >
                Tải lại dữ liệu mới nhất
              </Button>
            }
          >
            Dữ liệu sinh hiệu của hồ sơ này đã được người dùng khác cập nhật trước đó (
            <span className="font-mono">rowVersion</span> không còn khớp). Vui lòng tải lại dữ
            liệu mới nhất trước khi lưu đè.
          </Alert>
        )}

        {submitError && !conflictDetected && (
          <Alert variant="error" title="Không thể lưu sinh hiệu">
            {submitError}
          </Alert>
        )}

        {/* Live BMI Preview Strip */}
        <div className="flex flex-wrap items-center justify-between gap-3 rounded-md border border-[#E2E8F0] bg-white px-4 py-3">
          <div>
            <p className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
              Xem trước BMI trực tiếp
            </p>
            <div className="mt-1 flex items-baseline gap-2.5">
              <span className="font-mono text-xl font-bold text-slate-900 tabular-nums">
                {liveBmi ? liveBmi.bmi.toFixed(2) : '—'}
              </span>
              <span className="font-mono text-xs text-slate-500">kg/m²</span>
              {liveBmi && (
                <Badge
                  variant={
                    liveBmi.flag === 'NORMAL'
                      ? 'active'
                      : getAbnormalFlagBadgeVariant(liveBmi.flag)
                  }
                  withDot
                >
                  {liveBmi.categoryLabel}
                </Badge>
              )}
            </div>
          </div>
          <div className="text-right text-[11px] leading-snug text-slate-500">
            <p>Chỉ số BMI chính thức được tính</p>
            <p>và lưu trữ bởi Backend</p>
            {currentVitals?.bmi !== null && currentVitals?.bmi !== undefined && (
              <p className="mt-0.5 font-mono text-slate-700 tabular-nums">
                Đã lưu: {currentVitals.bmi.toFixed(1)} kg/m²
              </p>
            )}
          </div>
        </div>

        {/* Form */}
        <form
          id="vital-signs-form"
          onSubmit={handleSubmit(onSubmit)}
          noValidate
          className="space-y-4"
        >
          {/* Anthropometry */}
          <div className="rounded-md border border-[#E2E8F0] bg-[#FAFBFC] p-3.5 space-y-3">
            <p className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
              1. Chỉ số thể lực
            </p>
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <Input
                id="vs-height"
                type="number"
                step="0.1"
                min={25}
                max={250}
                autoFocus
                placeholder="VD: 168.5"
                label="Chiều cao (25.0 – 250.0)"
                className="font-mono tabular-nums"
                rightElement={<span className="font-mono text-xs">cm</span>}
                error={errors.heightCm?.message}
                {...register('heightCm')}
              />
              <Input
                id="vs-weight"
                type="number"
                step="0.1"
                min={0.5}
                max={350}
                placeholder="VD: 62.0"
                label="Cân nặng (0.5 – 350.0)"
                className="font-mono tabular-nums"
                rightElement={<span className="font-mono text-xs">kg</span>}
                error={errors.weightKg?.message}
                {...register('weightKg')}
              />
            </div>
          </div>

          {/* Vital Signs */}
          <div className="rounded-md border border-[#E2E8F0] bg-[#FAFBFC] p-3.5 space-y-3">
            <p className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
              2. Dấu hiệu sinh tồn
            </p>
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <div>
                <Input
                  id="vs-systolic"
                  type="number"
                  step="1"
                  min={40}
                  max={280}
                  placeholder="VD: 120"
                  label="Huyết áp tâm thu (40 – 280)"
                  className="font-mono tabular-nums"
                  rightElement={<span className="font-mono text-[11px]">mmHg</span>}
                  error={errors.systolicBp?.message}
                  {...register('systolicBp')}
                />
              </div>
              <div>
                <Input
                  id="vs-diastolic"
                  type="number"
                  step="1"
                  min={20}
                  max={180}
                  placeholder="VD: 80"
                  label="Huyết áp tâm trương (20 – 180)"
                  className="font-mono tabular-nums"
                  rightElement={<span className="font-mono text-[11px]">mmHg</span>}
                  error={errors.diastolicBp?.message}
                  {...register('diastolicBp')}
                />
              </div>
            </div>
            {bpFlag && bpFlag !== 'NORMAL' && (
              <div className="flex items-center gap-2 text-xs">
                <Badge variant={getAbnormalFlagBadgeVariant(bpFlag)} withDot>
                  Huyết áp {CLINICAL_ABNORMAL_FLAG_LABELS[bpFlag]}
                </Badge>
                <span className="text-slate-500">Ngưỡng tham khảo: 90–139 / 60–89 mmHg</span>
              </div>
            )}

            <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
              <div className="space-y-1">
                <Input
                  id="vs-pulse"
                  type="number"
                  step="1"
                  min={30}
                  max={240}
                  placeholder="VD: 76"
                  label="Mạch (30 – 240)"
                  className="font-mono tabular-nums"
                  rightElement={<span className="font-mono text-[10.5px]">l/p</span>}
                  error={errors.pulseRate?.message}
                  {...register('pulseRate')}
                />
                {pulseFlag && pulseFlag !== 'NORMAL' && (
                  <Badge variant={getAbnormalFlagBadgeVariant(pulseFlag)} withDot>
                    {CLINICAL_ABNORMAL_FLAG_LABELS[pulseFlag]}
                  </Badge>
                )}
              </div>

              <Input
                id="vs-resp"
                type="number"
                step="1"
                min={6}
                max={120}
                placeholder="VD: 18"
                label="Nhịp thở (6 – 120)"
                className="font-mono tabular-nums"
                rightElement={<span className="font-mono text-[10.5px]">l/p</span>}
                error={errors.respiratoryRate?.message}
                {...register('respiratoryRate')}
              />

              <div className="space-y-1">
                <Input
                  id="vs-temp"
                  type="number"
                  step="0.1"
                  min={30}
                  max={45}
                  placeholder="VD: 36.6"
                  label="Nhiệt độ (30 – 45)"
                  className="font-mono tabular-nums"
                  rightElement={<span className="font-mono text-xs">°C</span>}
                  error={errors.temperatureC?.message}
                  {...register('temperatureC')}
                />
                {tempFlag && tempFlag !== 'NORMAL' && (
                  <Badge variant={getAbnormalFlagBadgeVariant(tempFlag)} withDot>
                    {CLINICAL_ABNORMAL_FLAG_LABELS[tempFlag]}
                  </Badge>
                )}
              </div>
            </div>
          </div>

          {/* Physical Classification */}
          <div className="space-y-1.5">
            <div className="flex items-center justify-between">
              <label className="text-xs font-semibold text-slate-700">
                3. Phân loại thể lực (Mẫu số 03)
              </label>
              {watchedClass && (
                <button
                  type="button"
                  onClick={() => setValue('physicalClassification', '', { shouldDirty: true })}
                  className="text-[11px] font-medium text-slate-500 hover:text-slate-900"
                >
                  Bỏ chọn
                </button>
              )}
            </div>
            <div className="grid grid-cols-5 gap-1.5">
              {HEALTH_CLASSIFICATIONS.map((lvl) => {
                const value = String(lvl) as '1' | '2' | '3' | '4' | '5'
                const selected = watchedClass === value
                return (
                  <button
                    key={lvl}
                    type="button"
                    onClick={() =>
                      setValue('physicalClassification', value, {
                        shouldValidate: true,
                        shouldDirty: true,
                      })
                    }
                    className={cn(
                      'rounded-md border px-2 py-2 text-center text-xs font-semibold transition-colors',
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

          {/* Practitioner info or ADMIN picker */}
          {needsAdminPractitionerPick ? (
            <Select
              id="vs-practitioner"
              label="Nhân sự y tế thực hiện (Bắt buộc cho tài khoản ADMIN)"
              required
              options={[
                { value: '', label: '— Chọn nhân sự có GPHN hợp lệ —' },
                ...(practitionersQuery.data ?? []).map((p) => ({
                  value: p.id,
                  label: `${p.practitionerCode} — ${p.fullName} (${p.professionalTitle})`,
                })),
              ]}
              error={errors.practitionerId?.message}
              {...register('practitionerId')}
            />
          ) : (
            practitioner && (
              <p className="rounded-md border border-[#E2E8F0] bg-[#FAFBFC] px-3 py-2 text-xs text-slate-600">
                Nhân sự thực hiện:{' '}
                <span className="font-semibold text-slate-900">{practitioner.fullName}</span>{' '}
                <span className="font-mono text-slate-500">
                  ({practitioner.practitionerCode} · {practitioner.licenseNumber})
                </span>
              </p>
            )
          )}

          {(isUpdate || isAmended) && (
            <div className="space-y-1">
              <label htmlFor="vs-reason" className="block text-xs font-semibold text-slate-700">
                Ghi chú / Lý do cập nhật sinh hiệu {isAmended ? '(Đang đính chính)' : '(tùy chọn)'}
              </label>
              <textarea
                id="vs-reason"
                rows={2}
                placeholder="VD: Đo lại huyết áp sau khi người khám nghỉ ngơi 15 phút..."
                className="w-full rounded-md border border-[#E2E8F0] bg-white px-3 py-2 text-[13px] text-slate-900 placeholder:text-slate-400 focus:border-[#0F766E] focus:ring-2 focus:ring-[#0F766E]/15 focus:outline-none"
                {...register('reason')}
              />
              {errors.reason && (
                <p className="text-xs font-medium text-red-600">{errors.reason.message}</p>
              )}
            </div>
          )}
        </form>
      </div>
    </Modal>
  )
}

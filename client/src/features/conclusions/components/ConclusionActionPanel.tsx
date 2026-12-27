import { zodResolver } from '@hookform/resolvers/zod'
import { Download, ExternalLink, Lock, PenLine, RefreshCw } from 'lucide-react'
import { useMemo, useState } from 'react'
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
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
  Input,
  Select,
  useToast,
} from '../../../shared/components/ui'
import {
  HEALTH_CLASSIFICATIONS,
  HEALTH_CLASSIFICATION_DESCRIPTIONS,
  HEALTH_CLASSIFICATION_FULL_LABELS,
  HEALTH_CLASSIFICATION_LABELS,
  formatConclusionVersionLabel,
  getClinicalSourceTypeLabel,
  getHealthClassificationBadgeVariant,
  type HealthClassification,
} from '../../../shared/constants/domain'
import { cn } from '../../../shared/utils/cn'
import { formatDate, formatDateTime, getLicenseExpiryStatus } from '../../../shared/utils/format'
import { usePractitionersQuery } from '../../iam/hooks'
import { downloadMau03Pdf } from '../api'
import { useConcludeExamCaseMutation } from '../hooks'
import {
  concludeExamCaseFormSchema,
  getDefaultValidUntilIsoDate,
  type ConcludeExamCaseFormValues,
} from '../schemas'
import type { ExamCaseConclusionReviewDto } from '../types'

export function ConclusionActionPanel({
  review,
  onReloadLatest,
  onOpenAmendment,
}: {
  review: ExamCaseConclusionReviewDto
  onReloadLatest: () => Promise<void>
  onOpenAmendment: () => void
}) {
  const { isAdmin, practitioner } = useAuth()
  const toast = useToast()
  const concludeMutation = useConcludeExamCaseMutation()

  const [submitError, setSubmitError] = useState<string | null>(null)
  const [conflictDetected, setConflictDetected] = useState(false)
  const [isReloading, setIsReloading] = useState(false)
  const [pdfBusyMode, setPdfBusyMode] = useState<'download' | 'preview' | null>(null)

  const currentVersion = useMemo(
    () =>
      review.conclusionVersions.find((v) => v.isCurrent) ??
      review.conclusionVersions[0] ??
      null,
    [review.conclusionVersions],
  )

  const isLocked = review.status === 'CONCLUDED_LOCKED'
  const isAmended = review.status === 'AMENDED'
  const canConcludeStatus =
    review.status === 'READY_FOR_CONCLUSION' || review.status === 'AMENDED'
  const isClassificationApplicable = review.ruleEvaluation.isClassificationApplicable
  const suggestedClass = review.ruleEvaluation.suggestedClassification

  const needsAdminPractitionerPick = isAdmin && !practitioner && canConcludeStatus
  const practitionersQuery = usePractitionersQuery(
    { activeOnly: true, canConcludeKsk: true },
    needsAdminPractitionerPick,
  )

  const eligiblePractitioners = useMemo(() => {
    const list = practitionersQuery.data ?? []
    return list.filter((p) => {
      const expiry = getLicenseExpiryStatus(p.licenseExpiryDate)
      return p.isActive && p.canConcludeKsk && expiry.status !== 'expired'
    })
  }, [practitionersQuery.data])

  const defaultClassStr = !isClassificationApplicable
    ? ''
    : isAmended && currentVersion?.finalClassification
      ? String(currentVersion.finalClassification)
      : suggestedClass && suggestedClass >= 1 && suggestedClass <= 5
        ? String(suggestedClass)
        : ''

  const {
    register,
    handleSubmit,
    control,
    setValue,
    formState: { errors },
  } = useForm<ConcludeExamCaseFormValues>({
    resolver: zodResolver(concludeExamCaseFormSchema),
    defaultValues: {
      finalClassification: defaultClassStr,
      overrideReason: isAmended ? (currentVersion?.overrideReason ?? '') : '',
      currentDiseasesSummary: isAmended ? (currentVersion?.currentDiseasesSummary ?? '') : '',
      recommendations: isAmended ? (currentVersion?.recommendations ?? '') : '',
      validUntilDate:
        review.validUntilDate ?? getDefaultValidUntilIsoDate(review.purposeType),
      practitionerId: '',
    },
  })

  const watchedClass = useWatch({ control, name: 'finalClassification' })
  const selectedClassNum = watchedClass ? Number(watchedClass) : null
  const isOverride =
    isClassificationApplicable &&
    suggestedClass !== null &&
    selectedClassNum !== null &&
    selectedClassNum !== suggestedClass

  const handleReload = async () => {
    setIsReloading(true)
    setSubmitError(null)
    setConflictDetected(false)
    try {
      await onReloadLatest()
      toast.info('Đã tải lại dữ liệu hồ sơ mới nhất.')
    } finally {
      setIsReloading(false)
    }
  }

  const handlePdfAction = async (mode: 'download' | 'preview') => {
    setPdfBusyMode(mode)
    try {
      await downloadMau03Pdf(review.examCaseId, {
        caseCode: review.caseCode,
        versionNo: currentVersion?.versionNo,
        mode,
      })
      if (mode === 'download') {
        toast.success('Đã tải xuống Giấy khám sức khỏe (PDF Mẫu 03).')
      }
    } catch (err: unknown) {
      toast.error(extractApiErrorMessage(err, 'Không thể xuất Giấy khám sức khỏe PDF.'))
    } finally {
      setPdfBusyMode(null)
    }
  }

  const onSubmit = async (values: ConcludeExamCaseFormValues) => {
    setSubmitError(null)
    setConflictDetected(false)

    if (isClassificationApplicable && !selectedClassNum) {
      setSubmitError('Vui lòng chọn phân loại sức khỏe cuối cùng (Loại I – V).')
      return
    }

    if (isOverride && values.overrideReason.trim().length < 10) {
      setSubmitError(
        'Khi chọn phân loại khác gợi ý từ kết quả khám, vui lòng nhập lý do điều chỉnh tối thiểu 10 ký tự.',
      )
      return
    }

    if (needsAdminPractitionerPick && !values.practitionerId) {
      setSubmitError(
        'Tài khoản quản trị chưa gắn hồ sơ hành nghề — vui lòng chọn bác sĩ ký kết luận hợp lệ.',
      )
      return
    }

    try {
      const createdVersion = await concludeMutation.mutateAsync({
        caseId: review.examCaseId,
        payload: {
          finalClassification: isClassificationApplicable ? selectedClassNum : null,
          overrideReason:
            values.overrideReason.trim() === '' ? null : values.overrideReason.trim(),
          currentDiseasesSummary:
            values.currentDiseasesSummary.trim() === ''
              ? null
              : values.currentDiseasesSummary.trim(),
          recommendations:
            values.recommendations.trim() === '' ? null : values.recommendations.trim(),
          structuredConclusionJson: null,
          validUntilDate: values.validUntilDate.trim() === '' ? null : values.validUntilDate.trim(),
          rowVersion: review.rowVersion,
          practitionerId: needsAdminPractitionerPick ? values.practitionerId : null,
        },
      })

      toast.success(
        `Đã ký ${formatConclusionVersionLabel(createdVersion.versionNo)} và khóa sổ hồ sơ ${review.caseCode}.`,
      )
      await onReloadLatest()
    } catch (err: unknown) {
      if (isConcurrencyConflictError(err)) {
        setConflictDetected(true)
      }
      setSubmitError(extractApiErrorMessage(err, 'Không thể chốt kết luận hồ sơ.'))
    }
  }

  return (
    <Card>
      <CardHeader>
        <div>
          <CardTitle>{isLocked ? 'Kết luận đã khóa sổ' : isAmended ? 'Chốt bản đính chính mới' : 'Kết luận sức khỏe'}</CardTitle>
          <CardDescription>
            {isLocked
              ? 'Hồ sơ đã được ký pháp lý và chuyển sang chế độ chỉ đọc'
              : isAmended
                ? 'Sau khi chốt, bản đính chính mới sẽ thay thế bản hiện hành và khóa sổ lại'
                : 'Xác nhận phân loại sức khỏe cuối cùng và khóa sổ hồ sơ'}
          </CardDescription>
        </div>
        {isLocked && <Lock className="h-4 w-4 shrink-0 text-[#0F766E]" />}
      </CardHeader>

      <CardContent className="space-y-4">
        {/* System Classification Suggestion */}
        <div className="rounded-md border border-[#E2E8F0] bg-[#FAFBFC] p-3">
          <p className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            Gợi ý phân loại sức khỏe
          </p>
          {!isClassificationApplicable ? (
            <p className="mt-1 text-xs leading-relaxed text-slate-700">
              Hồ sơ khám theo yêu cầu — không áp dụng phân loại sức khỏe tổng quát.
            </p>
          ) : suggestedClass && suggestedClass >= 1 && suggestedClass <= 5 ? (
            <div className="mt-1.5 space-y-2">
              <div className="flex flex-wrap items-center gap-2">
                <Badge variant={getHealthClassificationBadgeVariant(suggestedClass)}>
                  {HEALTH_CLASSIFICATION_FULL_LABELS[suggestedClass as HealthClassification]}
                </Badge>
              </div>
              {review.ruleEvaluation.decidingSources.length > 0 && (
                <div className="space-y-1 border-t border-slate-200/80 pt-2">
                  <p className="text-[11px] text-slate-500">Căn cứ mức phân loại nặng nhất:</p>
                  <ul className="space-y-1 text-xs text-slate-700">
                    {review.ruleEvaluation.decidingSources.map((src) => (
                      <li key={`${src.sourceType}-${src.sourceId}`} className="leading-snug">
                        <span className="font-semibold text-slate-900">{src.sourceName}</span>
                        <span className="text-slate-500">
                          {' '}
                          ({getClinicalSourceTypeLabel(src.sourceType)})
                        </span>
                        {src.conclusionSummary && (
                          <span className="block text-[11.5px] text-slate-500">
                            {src.conclusionSummary}
                          </span>
                        )}
                      </li>
                    ))}
                  </ul>
                </div>
              )}
            </div>
          ) : (
            <p className="mt-1 text-xs text-slate-500">
              Chưa có dữ liệu phân loại thể lực hoặc chuyên khoa đã hoàn tất.
            </p>
          )}
        </div>

        {/* Locked Read-Only Mode */}
        {isLocked ? (
          <div className="space-y-3">
            {currentVersion && (
              <dl className="divide-y divide-slate-100 rounded-md border border-[#E2E8F0] text-[12.5px]">
                <div className="flex items-center justify-between gap-2 px-3 py-2">
                  <dt className="text-slate-500">Phiên bản hiện hành</dt>
                  <dd className="font-semibold text-slate-900">
                    {formatConclusionVersionLabel(currentVersion.versionNo)}
                  </dd>
                </div>
                {isClassificationApplicable && (
                  <div className="flex items-center justify-between gap-2 px-3 py-2">
                    <dt className="text-slate-500">Phân loại cuối cùng</dt>
                    <dd>
                      {currentVersion.finalClassification &&
                      currentVersion.finalClassification >= 1 &&
                      currentVersion.finalClassification <= 5 ? (
                        <Badge
                          variant={getHealthClassificationBadgeVariant(
                            currentVersion.finalClassification,
                          )}
                        >
                          {
                            HEALTH_CLASSIFICATION_FULL_LABELS[
                              currentVersion.finalClassification as HealthClassification
                            ]
                          }
                        </Badge>
                      ) : (
                        <span className="text-slate-500">—</span>
                      )}
                    </dd>
                  </div>
                )}
                <div className="flex items-center justify-between gap-2 px-3 py-2">
                  <dt className="text-slate-500">Bác sĩ kết luận</dt>
                  <dd className="text-right font-medium text-slate-900">
                    {currentVersion.concludedByName ?? '—'}
                    {currentVersion.concludedByLicenseNumber && (
                      <span className="block font-mono text-[11px] font-normal text-slate-500">
                        GPHN: {currentVersion.concludedByLicenseNumber}
                      </span>
                    )}
                  </dd>
                </div>
                <div className="flex items-center justify-between gap-2 px-3 py-2">
                  <dt className="text-slate-500">Thời gian ký</dt>
                  <dd className="font-mono text-xs text-slate-700 tabular-nums">
                    {formatDateTime(currentVersion.concludedAt)}
                  </dd>
                </div>
                {review.validUntilDate && (
                  <div className="flex items-center justify-between gap-2 px-3 py-2">
                    <dt className="text-slate-500">Hiệu lực đến ngày</dt>
                    <dd className="font-mono text-xs font-medium text-slate-800 tabular-nums">
                      {formatDate(review.validUntilDate)}
                    </dd>
                  </div>
                )}
                {currentVersion.currentDiseasesSummary && (
                  <div className="px-3 py-2">
                    <dt className="text-[11.5px] text-slate-500">Các bệnh, tật hiện tại</dt>
                    <dd className="mt-0.5 leading-relaxed text-slate-800">
                      {currentVersion.currentDiseasesSummary}
                    </dd>
                  </div>
                )}
                {currentVersion.recommendations && (
                  <div className="px-3 py-2">
                    <dt className="text-[11.5px] text-slate-500">Khuyến nghị / Tư vấn</dt>
                    <dd className="mt-0.5 leading-relaxed text-slate-800">
                      {currentVersion.recommendations}
                    </dd>
                  </div>
                )}
                {currentVersion.overrideReason && (
                  <div className="bg-[#FFFBEB] px-3 py-2">
                    <dt className="text-[11.5px] font-semibold text-[#B45309]">
                      Lý do điều chỉnh phân loại
                    </dt>
                    <dd className="mt-0.5 text-xs text-slate-900">
                      {currentVersion.overrideReason}
                    </dd>
                  </div>
                )}
              </dl>
            )}

            <div className="space-y-2 pt-1">
              <Button
                variant="primary"
                className="w-full"
                isLoading={pdfBusyMode === 'download'}
                disabled={pdfBusyMode !== null}
                leftIcon={<Download className="h-4 w-4" />}
                onClick={() => void handlePdfAction('download')}
              >
                Tải Giấy KSK (PDF Mẫu 03)
              </Button>
              <div className="grid grid-cols-2 gap-2">
                <Button
                  variant="outline"
                  size="sm"
                  isLoading={pdfBusyMode === 'preview'}
                  disabled={pdfBusyMode !== null}
                  leftIcon={<ExternalLink className="h-3.5 w-3.5" />}
                  onClick={() => void handlePdfAction('preview')}
                >
                  Xem nhanh PDF
                </Button>
                <Button
                  variant="outline"
                  size="sm"
                  leftIcon={<PenLine className="h-3.5 w-3.5" />}
                  onClick={onOpenAmendment}
                >
                  Mở đính chính hồ sơ
                </Button>
              </div>
            </div>
          </div>
        ) : (
          /* Writable Form Mode (READY_FOR_CONCLUSION / AMENDED) */
          <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-3.5">
            {conflictDetected && (
              <Alert
                variant="warning"
                title="Hồ sơ vừa được cập nhật bởi người khác"
                action={
                  <Button
                    variant="outline"
                    size="xs"
                    isLoading={isReloading}
                    leftIcon={<RefreshCw className="h-3.5 w-3.5" />}
                    onClick={() => void handleReload()}
                  >
                    Tải lại hồ sơ mới nhất
                  </Button>
                }
              >
                Dữ liệu trên màn hình đã cũ. Vui lòng tải lại trước khi chốt kết luận.
              </Alert>
            )}

            {submitError && !conflictDetected && (
              <Alert variant="error" title="Không thể chốt kết luận">
                {submitError}
              </Alert>
            )}

            {needsAdminPractitionerPick && (
              <Select
                id="conclusion-practitioner"
                label="Bác sĩ ký kết luận"
                required
                options={[
                  { value: '', label: '— Chọn bác sĩ có thẩm quyền ký KSK —' },
                  ...eligiblePractitioners.map((p) => ({
                    value: p.id,
                    label: `${p.fullName} — ${p.licenseNumber}`,
                  })),
                ]}
                error={errors.practitionerId?.message}
                {...register('practitionerId')}
              />
            )}

            {isClassificationApplicable && (
              <div className="space-y-1.5">
                <label className="block text-xs font-semibold text-slate-700">
                  Phân loại sức khỏe cuối cùng <span className="text-[#BE123C]">*</span>
                </label>
                <div className="grid grid-cols-5 gap-1.5">
                  {HEALTH_CLASSIFICATIONS.map((lvl) => {
                    const value = String(lvl)
                    const selected = watchedClass === value
                    const isRiskLevel = lvl === 4 || lvl === 5
                    return (
                      <button
                        key={lvl}
                        type="button"
                        onClick={() =>
                          setValue('finalClassification', value, {
                            shouldValidate: true,
                            shouldDirty: true,
                          })
                        }
                        className={cn(
                          'rounded-md border px-1.5 py-2 text-center transition-colors',
                          selected
                            ? isRiskLevel
                              ? 'border-[#FECDD3] bg-[#FFF1F2] text-[#BE123C]'
                              : 'border-[#0F766E] bg-[#F0FDFA] text-[#0F766E]'
                            : 'border-[#E2E8F0] bg-white text-slate-700 hover:bg-slate-50',
                        )}
                      >
                        <span className="block text-xs font-semibold">
                          {HEALTH_CLASSIFICATION_LABELS[lvl]}
                        </span>
                        <span className="block text-[10px] opacity-80">
                          {HEALTH_CLASSIFICATION_DESCRIPTIONS[lvl]}
                        </span>
                      </button>
                    )
                  })}
                </div>
              </div>
            )}

            {isOverride && (
              <div className="space-y-1 rounded-md border border-[#FDE68A] bg-[#FFFBEB] p-3">
                <label
                  htmlFor="conclusion-override-reason"
                  className="block text-xs font-semibold text-[#B45309]"
                >
                  Lý do điều chỉnh phân loại <span className="text-[#BE123C]">*</span>
                </label>
                <p className="text-[11px] text-slate-700">
                  Bạn đang chọn khác với gợi ý hệ thống (
                  {HEALTH_CLASSIFICATION_LABELS[suggestedClass as HealthClassification]}). Bắt buộc
                  nhập tối thiểu 10 ký tự.
                </p>
                <textarea
                  id="conclusion-override-reason"
                  rows={2}
                  placeholder="Ghi rõ căn cứ lâm sàng khi điều chỉnh phân loại..."
                  className="w-full rounded-md border border-[#FDE68A] bg-white px-2.5 py-2 text-[12.5px] text-slate-900 placeholder:text-slate-400 focus:border-[#B45309] focus:outline-none"
                  {...register('overrideReason')}
                />
                {errors.overrideReason && (
                  <p className="text-xs font-medium text-[#BE123C]">
                    {errors.overrideReason.message}
                  </p>
                )}
              </div>
            )}

            <div className="space-y-1">
              <label
                htmlFor="conclusion-diseases"
                className="block text-xs font-semibold text-slate-700"
              >
                Các bệnh, tật hiện tại
              </label>
              <textarea
                id="conclusion-diseases"
                rows={3}
                placeholder="Ghi nhận các bệnh lý hoặc bất thường phát hiện trong đợt khám..."
                className="w-full rounded-md border border-[#E2E8F0] bg-white px-3 py-2 text-[13px] text-slate-900 placeholder:text-slate-400 focus:border-[#0F766E] focus:ring-2 focus:ring-[#0F766E]/15 focus:outline-none"
                {...register('currentDiseasesSummary')}
              />
              {errors.currentDiseasesSummary && (
                <p className="text-xs font-medium text-[#BE123C]">
                  {errors.currentDiseasesSummary.message}
                </p>
              )}
            </div>

            <div className="space-y-1">
              <label
                htmlFor="conclusion-recommendations"
                className="block text-xs font-semibold text-slate-700"
              >
                Khuyến nghị / Tư vấn
              </label>
              <textarea
                id="conclusion-recommendations"
                rows={2}
                placeholder="Hướng dẫn theo dõi, tái khám hoặc điều chỉnh lối sống..."
                className="w-full rounded-md border border-[#E2E8F0] bg-white px-3 py-2 text-[13px] text-slate-900 placeholder:text-slate-400 focus:border-[#0F766E] focus:ring-2 focus:ring-[#0F766E]/15 focus:outline-none"
                {...register('recommendations')}
              />
              {errors.recommendations && (
                <p className="text-xs font-medium text-[#BE123C]">
                  {errors.recommendations.message}
                </p>
              )}
            </div>

            <Input
              id="conclusion-valid-until"
              type="date"
              label="Ngày hết hạn Giấy KSK"
              className="font-mono tabular-nums"
              error={errors.validUntilDate?.message}
              {...register('validUntilDate')}
            />

            <Button
              type="submit"
              variant="primary"
              className="w-full"
              disabled={!review.readiness.isReady || !canConcludeStatus}
              isLoading={concludeMutation.isPending}
              leftIcon={<Lock className="h-4 w-4" />}
            >
              {isAmended ? 'Chốt bản đính chính & khóa sổ' : 'Chốt kết luận & khóa sổ'}
            </Button>

            {!review.readiness.isReady && (
              <p className="text-center text-[11.5px] text-[#B45309]">
                Cần hoàn tất đầy đủ các hạng mục bắt buộc trước khi chốt kết luận.
              </p>
            )}
          </form>
        )}
      </CardContent>
    </Card>
  )
}

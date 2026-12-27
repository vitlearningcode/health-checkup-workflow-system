import { ArrowLeft, History, ScrollText } from 'lucide-react'
import { useMemo, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { useAuth } from '../../app/useAuth'
import { extractApiErrorMessage } from '../../shared/api/problemDetails'
import { StickyPatientContextBar } from '../../shared/components/clinical'
import { Alert, Button, PageLoader } from '../../shared/components/ui'
import {
  AUDIT_LOGS_ALLOWED_ROLES,
  PATIENT_HISTORY_ALLOWED_ROLES,
} from '../../shared/constants/domain'
import {
  countPositiveMedicalHistory,
  parseMedicalHistoryJson,
  parsePatientSnapshotJson,
} from '../reception/medicalHistoryQuestions'
import { AbnormalHighlightsCard } from './components/AbnormalHighlightsCard'
import { CaseAuditLogsDrawer } from './components/CaseAuditLogsDrawer'
import { ClinicalStationsReviewSection } from './components/ClinicalStationsReviewSection'
import { ConclusionActionPanel } from './components/ConclusionActionPanel'
import { ConclusionVersionsPanel } from './components/ConclusionVersionsPanel'
import { DiagnosticsReviewSection } from './components/DiagnosticsReviewSection'
import { MedicalHistorySummaryCard } from './components/MedicalHistorySummaryCard'
import { OpenAmendmentModal } from './components/OpenAmendmentModal'
import { VitalSignsSummaryStrip } from './components/VitalSignsSummaryStrip'
import { useExamCaseConclusionReviewQuery } from './hooks'
import { buildVietnameseReadinessItems } from './schemas'

export function ConclusionReviewPage() {
  const { caseId } = useParams<{ caseId: string }>()
  const { hasAnyRole } = useAuth()
  const reviewQuery = useExamCaseConclusionReviewQuery(caseId)

  const [showAllHistory, setShowAllHistory] = useState(false)
  const [isAmendModalOpen, setIsAmendModalOpen] = useState(false)
  const [isAuditDrawerOpen, setIsAuditDrawerOpen] = useState(false)

  const review = reviewQuery.data
  const patientSnapshot = useMemo(
    () => parsePatientSnapshotJson(review?.patientSnapshotJson),
    [review?.patientSnapshotJson],
  )
  const positiveHistoryCount = useMemo(() => {
    if (!review) return 0
    return countPositiveMedicalHistory(parseMedicalHistoryJson(review.medicalHistoryJson))
  }, [review])

  if (reviewQuery.isLoading) {
    return <PageLoader message="Đang tải dữ liệu rà soát hồ sơ kết luận..." />
  }

  if (reviewQuery.isError || !review) {
    return (
      <div className="space-y-3">
        <Link
          to="/conclusions"
          className="inline-flex items-center gap-1 text-xs font-medium text-slate-500 hover:text-[#0F766E]"
        >
          <ArrowLeft className="h-3.5 w-3.5" />
          Quay lại Hàng đợi Kết luận
        </Link>
        <Alert variant="error" title="Không tải được hồ sơ kết luận">
          {extractApiErrorMessage(reviewQuery.error)}
        </Alert>
      </div>
    )
  }

  const displayName = patientSnapshot?.fullName || review.livePatient.fullName
  const displayDob = patientSnapshot?.dateOfBirth || review.livePatient.dateOfBirth
  const displayGender = patientSnapshot?.gender || review.livePatient.gender
  const displayCitizenId = patientSnapshot?.citizenId || review.livePatient.citizenId

  const missingItems = buildVietnameseReadinessItems(review.readiness, review.billingStatus)
  const canViewHistory = hasAnyRole(PATIENT_HISTORY_ALLOWED_ROLES)
  const canViewAudit = hasAnyRole(AUDIT_LOGS_ALLOWED_ROLES)

  const handleReloadLatest = async () => {
    await reviewQuery.refetch()
  }

  const scrollToHistory = () => {
    setShowAllHistory(true)
    const el = document.getElementById('section-medical-history')
    el?.scrollIntoView({ behavior: 'smooth', block: 'start' })
  }

  return (
    <div className="space-y-4">
      <StickyPatientContextBar
        backTo="/conclusions"
        backLabel="Hàng đợi"
        patientFullName={displayName}
        dateOfBirth={displayDob}
        gender={displayGender}
        caseCode={review.caseCode}
        citizenId={displayCitizenId}
        purposeType={review.purposeType}
        examMode={review.examMode}
        servicePackageName={review.servicePackageName}
        status={review.status}
        positiveHistoryCount={positiveHistoryCount}
        onQuickHistoryClick={scrollToHistory}
        actions={
          <>
            {canViewHistory && (
              <Link
                to={`/patients/${review.patientId}/history`}
                className="inline-flex h-8 items-center gap-1.5 rounded-md border border-[#E2E8F0] bg-white px-2.5 text-xs font-medium text-slate-700 transition-colors hover:border-slate-300 hover:bg-slate-50 hover:text-slate-900"
              >
                <History className="h-3.5 w-3.5 text-slate-500" />
                Lịch sử KSK
              </Link>
            )}
            {canViewAudit && (
              <Button
                variant="outline"
                size="xs"
                leftIcon={<ScrollText className="h-3.5 w-3.5" />}
                onClick={() => setIsAuditDrawerOpen(true)}
              >
                Nhật ký hồ sơ
              </Button>
            )}
          </>
        }
      />

      <div className="grid grid-cols-1 items-start gap-4 lg:grid-cols-12">
        {/* Left Clinical Review Column (8/12) */}
        <div className="space-y-4 lg:col-span-8">
          {!review.readiness.isReady && (
            <Alert variant="warning" title="Hồ sơ chưa đủ điều kiện hoàn tất kết luận">
              <ul className="mt-1 list-inside list-disc space-y-0.5">
                {missingItems.map((msg, idx) => (
                  <li key={idx}>{msg}</li>
                ))}
              </ul>
            </Alert>
          )}

          {review.status === 'AMENDED' && review.pendingAmendmentReason && (
            <Alert variant="warning" title="Hồ sơ đang mở đính chính">
              <p>
                Lý do mở đính chính:{' '}
                <strong className="text-slate-900">{review.pendingAmendmentReason}</strong>
              </p>
            </Alert>
          )}

          <AbnormalHighlightsCard
            highlights={review.ruleEvaluation.abnormalHighlights}
            stations={review.stations}
          />

          <MedicalHistorySummaryCard
            medicalHistoryJson={review.medicalHistoryJson}
            historyDeclaredAt={review.historyDeclaredAt}
            patientGender={displayGender}
            showAll={showAllHistory}
            onToggleShowAll={() => setShowAllHistory((prev) => !prev)}
          />

          <VitalSignsSummaryStrip
            vitalSigns={review.vitalSigns}
            requiresVitals={review.requiresVitals}
          />

          <ClinicalStationsReviewSection stations={review.stations} />

          <DiagnosticsReviewSection
            orders={review.diagnosticOrders}
            patientGender={displayGender}
          />
        </div>

        {/* Right Sticky Conclusion Column (4/12) */}
        <div className="space-y-4 lg:sticky lg:top-[128px] lg:col-span-4">
          <ConclusionActionPanel
            key={`${review.examCaseId}-${review.status}-${review.rowVersion}-${review.conclusionVersions.length}`}
            review={review}
            onReloadLatest={handleReloadLatest}
            onOpenAmendment={() => setIsAmendModalOpen(true)}
          />

          <ConclusionVersionsPanel
            caseCode={review.caseCode}
            versions={review.conclusionVersions}
          />
        </div>
      </div>

      <OpenAmendmentModal
        isOpen={isAmendModalOpen}
        onClose={() => setIsAmendModalOpen(false)}
        review={review}
        onSuccess={handleReloadLatest}
        onConflictReload={handleReloadLatest}
      />

      <CaseAuditLogsDrawer
        isOpen={isAuditDrawerOpen}
        onClose={() => setIsAuditDrawerOpen(false)}
        caseId={review.examCaseId}
        caseCode={review.caseCode}
      />
    </div>
  )
}

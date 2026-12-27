import { useMemo } from 'react'
import {
  Button,
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from '../../../shared/components/ui'
import type { PatientGender } from '../../../shared/constants/domain'
import { cn } from '../../../shared/utils/cn'
import { formatDateTime } from '../../../shared/utils/format'
import {
  PERSONAL_HISTORY_QUESTIONS,
  parseMedicalHistoryJson,
} from '../../reception/medicalHistoryQuestions'

export function MedicalHistorySummaryCard({
  medicalHistoryJson,
  historyDeclaredAt,
  patientGender,
  showAll,
  onToggleShowAll,
}: {
  medicalHistoryJson: string
  historyDeclaredAt: string | null
  patientGender: PatientGender
  showAll: boolean
  onToggleShowAll: () => void
}) {
  const history = useMemo(
    () => parseMedicalHistoryJson(medicalHistoryJson),
    [medicalHistoryJson],
  )

  const positiveQuestions = useMemo(
    () => PERSONAL_HISTORY_QUESTIONS.filter((q) => history.personalChecklist[q.key]),
    [history.personalChecklist],
  )

  const hasObstetric =
    patientGender === 'FEMALE' && Boolean(history.obstetricHistory?.trim())
  const hasAnySpecial =
    history.familyHistory.hasDisease ||
    history.currentTreatment.isUnderTreatment ||
    hasObstetric ||
    positiveQuestions.length > 0 ||
    Boolean(history.otherDiseaseDetails?.trim())

  const questionsToShow = showAll ? PERSONAL_HISTORY_QUESTIONS : positiveQuestions

  return (
    <Card id="section-medical-history">
      <CardHeader>
        <div>
          <CardTitle>Tiền sử sức khỏe (22 câu hỏi Mẫu 03)</CardTitle>
          <CardDescription>
            {historyDeclaredAt
              ? `Khai báo lúc ${formatDateTime(historyDeclaredAt)}`
              : 'Chưa có mốc thời gian khai báo tiền sử'}
          </CardDescription>
        </div>
        <Button variant="outline" size="xs" onClick={onToggleShowAll}>
          {showAll ? 'Thu gọn mục "Có"' : 'Xem toàn bộ 22 câu'}
        </Button>
      </CardHeader>

      <CardContent className="space-y-3">
        {!hasAnySpecial && !showAll ? (
          <p className="text-[13px] text-slate-600">
            Không ghi nhận tiền sử bệnh lý đặc biệt.
          </p>
        ) : (
          <>
            {(history.familyHistory.hasDisease ||
              history.currentTreatment.isUnderTreatment ||
              hasObstetric ||
              showAll) && (
              <div className="grid grid-cols-1 gap-2.5 sm:grid-cols-2">
                {(history.familyHistory.hasDisease || showAll) && (
                  <div
                    className={cn(
                      'rounded-md border px-3 py-2 text-xs',
                      history.familyHistory.hasDisease
                        ? 'border-[#FDE68A] bg-[#FFFBEB] text-slate-900'
                        : 'border-[#E2E8F0] bg-[#FAFBFC] text-slate-600',
                    )}
                  >
                    <p
                      className={cn(
                        'font-semibold',
                        history.familyHistory.hasDisease ? 'text-[#B45309]' : 'text-slate-700',
                      )}
                    >
                      Tiền sử gia đình
                    </p>
                    <p className="mt-0.5">
                      {history.familyHistory.hasDisease
                        ? `Có — ${history.familyHistory.details || 'Chưa ghi chi tiết'}`
                        : 'Không'}
                    </p>
                  </div>
                )}

                {(history.currentTreatment.isUnderTreatment || showAll) && (
                  <div
                    className={cn(
                      'rounded-md border px-3 py-2 text-xs',
                      history.currentTreatment.isUnderTreatment
                        ? 'border-[#FDE68A] bg-[#FFFBEB] text-slate-900'
                        : 'border-[#E2E8F0] bg-[#FAFBFC] text-slate-600',
                    )}
                  >
                    <p
                      className={cn(
                        'font-semibold',
                        history.currentTreatment.isUnderTreatment
                          ? 'text-[#B45309]'
                          : 'text-slate-700',
                      )}
                    >
                      Thuốc / Điều trị hiện tại
                    </p>
                    <p className="mt-0.5">
                      {history.currentTreatment.isUnderTreatment
                        ? `Có — ${history.currentTreatment.details || 'Chưa ghi chi tiết'}`
                        : 'Không'}
                    </p>
                  </div>
                )}

                {patientGender === 'FEMALE' && (hasObstetric || showAll) && (
                  <div
                    className={cn(
                      'rounded-md border px-3 py-2 text-xs sm:col-span-2',
                      hasObstetric
                        ? 'border-[#FDE68A] bg-[#FFFBEB] text-slate-900'
                        : 'border-[#E2E8F0] bg-[#FAFBFC] text-slate-600',
                    )}
                  >
                    <p
                      className={cn(
                        'font-semibold',
                        hasObstetric ? 'text-[#B45309]' : 'text-slate-700',
                      )}
                    >
                      Tiền sử sản phụ khoa
                    </p>
                    <p className="mt-0.5">{history.obstetricHistory || 'Không ghi nhận'}</p>
                  </div>
                )}
              </div>
            )}

            {(questionsToShow.length > 0 || history.otherDiseaseDetails) && (
              <div className="overflow-hidden rounded-md border border-[#E2E8F0]">
                <div className="flex items-center justify-between border-b border-[#E2E8F0] bg-[#F8FAFC] px-3 py-1.5 text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
                  <span>Tiền sử bệnh bản thân</span>
                  <span className="font-mono tabular-nums">
                    {positiveQuestions.length} / 22 mục &ldquo;Có&rdquo;
                  </span>
                </div>
                <ul className="divide-y divide-slate-100">
                  {questionsToShow.map((q) => {
                    const isYes = history.personalChecklist[q.key]
                    return (
                      <li
                        key={q.key}
                        className={cn(
                          'flex items-center justify-between gap-3 px-3 py-1.5 text-[12.5px]',
                          isYes && 'bg-[#FFFBEB]',
                        )}
                      >
                        <div className="flex min-w-0 items-start gap-2">
                          <span className="shrink-0 font-mono text-[11px] text-slate-400 tabular-nums">
                            {q.index}
                          </span>
                          <span className={isYes ? 'font-medium text-slate-900' : 'text-slate-600'}>
                            {q.label}
                          </span>
                        </div>
                        <span
                          className={cn(
                            'shrink-0 text-[11.5px] font-semibold',
                            isYes ? 'text-[#B45309]' : 'text-slate-400',
                          )}
                        >
                          {isYes ? '! Có' : 'Không'}
                        </span>
                      </li>
                    )
                  })}
                </ul>

                {history.otherDiseaseDetails && (
                  <div className="border-t border-[#FDE68A] bg-[#FFFBEB] px-3 py-2 text-xs text-slate-900">
                    <span className="font-semibold text-[#B45309]">Chi tiết bệnh khác: </span>
                    <span>{history.otherDiseaseDetails}</span>
                  </div>
                )}
              </div>
            )}
          </>
        )}
      </CardContent>
    </Card>
  )
}

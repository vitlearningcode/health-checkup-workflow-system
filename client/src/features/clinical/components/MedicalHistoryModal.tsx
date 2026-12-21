import { useMemo, useState } from 'react'
import { Button, Modal } from '../../../shared/components/ui'
import type { PatientGender } from '../../../shared/constants/domain'
import { cn } from '../../../shared/utils/cn'
import {
  PERSONAL_HISTORY_QUESTIONS,
  parseMedicalHistoryJson,
} from '../../reception/medicalHistoryQuestions'

export function MedicalHistoryModal({
  isOpen,
  onClose,
  caseCode,
  patientFullName,
  patientGender,
  medicalHistoryJson,
}: {
  isOpen: boolean
  onClose: () => void
  caseCode: string
  patientFullName: string
  patientGender: PatientGender
  medicalHistoryJson: string
}) {
  const [showAll, setShowAll] = useState(false)

  const history = useMemo(
    () => parseMedicalHistoryJson(medicalHistoryJson),
    [medicalHistoryJson],
  )
  const positiveQuestions = useMemo(
    () => PERSONAL_HISTORY_QUESTIONS.filter((q) => history.personalChecklist[q.key]),
    [history.personalChecklist],
  )

  const list = showAll ? PERSONAL_HISTORY_QUESTIONS : positiveQuestions

  return (
    <Modal
      isOpen={isOpen}
      onClose={onClose}
      size="lg"
      title={`Tiền sử bệnh (22 câu Mẫu số 03) — ${caseCode}`}
      description={`Người khám: ${patientFullName}`}
      footer={
        <Button variant="outline" onClick={onClose}>
          Đóng
        </Button>
      }
    >
      <div className="space-y-3">
        <div className="grid grid-cols-1 gap-2.5 sm:grid-cols-2">
          <div
            className={cn(
              'rounded-md border px-3 py-2 text-xs',
              history.familyHistory.hasDisease
                ? 'border-amber-200 bg-amber-50/70'
                : 'border-[#E2E8F0] bg-[#FAFBFC]',
            )}
          >
            <p className="font-semibold text-slate-700">Tiền sử gia đình</p>
            <p className="mt-0.5 text-slate-800">
              {history.familyHistory.hasDisease
                ? `Có — ${history.familyHistory.details || 'Chưa ghi chi tiết'}`
                : 'Không'}
            </p>
          </div>
          <div
            className={cn(
              'rounded-md border px-3 py-2 text-xs',
              history.currentTreatment.isUnderTreatment
                ? 'border-amber-200 bg-amber-50/70'
                : 'border-[#E2E8F0] bg-[#FAFBFC]',
            )}
          >
            <p className="font-semibold text-slate-700">Thuốc / Điều trị hiện tại</p>
            <p className="mt-0.5 text-slate-800">
              {history.currentTreatment.isUnderTreatment
                ? `Có — ${history.currentTreatment.details || 'Chưa ghi chi tiết'}`
                : 'Không'}
            </p>
          </div>
        </div>

        {patientGender === 'FEMALE' && (
          <div className="rounded-md border border-[#E2E8F0] bg-[#FAFBFC] px-3 py-2 text-xs">
            <p className="font-semibold text-slate-700">Tiền sử sản phụ khoa</p>
            <p className="mt-0.5 text-slate-800">
              {history.obstetricHistory || 'Không ghi nhận'}
            </p>
          </div>
        )}

        <div className="flex items-center justify-between">
          <span className="text-xs font-semibold text-slate-700">
            Tiền sử bản thân ({positiveQuestions.length} / 22 mục &ldquo;Có&rdquo;)
          </span>
          <Button variant="outline" size="xs" onClick={() => setShowAll((prev) => !prev)}>
            {showAll ? 'Chỉ xem mục "Có"' : 'Xem đủ 22 câu'}
          </Button>
        </div>

        <div className="overflow-hidden rounded-md border border-[#E2E8F0]">
          {list.length === 0 ? (
            <p className="px-3.5 py-3 text-xs text-slate-600">
              Tất cả 22 câu hỏi tiền sử bản thân đều trả lời <strong>Không</strong>.
            </p>
          ) : (
            <ul className="divide-y divide-slate-100">
              {list.map((q) => {
                const isYes = history.personalChecklist[q.key]
                return (
                  <li
                    key={q.key}
                    className={cn(
                      'flex items-center justify-between gap-3 px-3.5 py-2 text-[12.5px]',
                      isYes && 'bg-amber-50/50',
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
                        'shrink-0 font-mono text-[11.5px] font-semibold',
                        isYes ? 'text-amber-700' : 'text-slate-400',
                      )}
                    >
                      {isYes ? 'CÓ' : 'Không'}
                    </span>
                  </li>
                )
              })}
            </ul>
          )}

          {history.otherDiseaseDetails && (
            <div className="border-t border-[#E2E8F0] bg-amber-50/40 px-3.5 py-2 text-xs text-slate-800">
              <strong>Chi tiết bệnh khác:</strong> {history.otherDiseaseDetails}
            </div>
          )}
        </div>
      </div>
    </Modal>
  )
}

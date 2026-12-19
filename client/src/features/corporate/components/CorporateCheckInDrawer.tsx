import { CheckCircle2 } from 'lucide-react'
import { useState } from 'react'
import { extractApiErrorMessage } from '../../../shared/api/problemDetails'
import { Alert, Button, Modal, PageLoader, useToast } from '../../../shared/components/ui'
import { PATIENT_GENDER_LABELS } from '../../../shared/constants/domain'
import { formatCurrencyVnd, formatDate } from '../../../shared/utils/format'
import { MedicalHistoryForm } from '../../reception/components/MedicalHistoryForm'
import { useExamCaseDetailQuery } from '../../reception/hooks'
import {
  createDefaultMedicalHistory,
  normalizeMedicalHistoryForGender,
  parseMedicalHistoryJson,
} from '../../reception/medicalHistoryQuestions'
import type { MedicalHistoryPayloadDto } from '../../reception/types'
import { useCheckInCorporateCaseMutation } from '../hooks'
import type { CorporateCheckInQueueItemDto } from '../types'

export interface CorporateCheckInDrawerProps {
  contractId: string
  item: CorporateCheckInQueueItemDto | null
  onClose: () => void
}

export function CorporateCheckInDrawer({
  contractId,
  item,
  onClose,
}: CorporateCheckInDrawerProps) {
  if (!item) {
    return null
  }

  return (
    <CorporateCheckInDrawerInner
      key={item.examCaseId}
      contractId={contractId}
      item={item}
      onClose={onClose}
    />
  )
}

function CorporateCheckInDrawerInner({
  contractId,
  item,
  onClose,
}: {
  contractId: string
  item: CorporateCheckInQueueItemDto
  onClose: () => void
}) {
  const toast = useToast()
  const detailQuery = useExamCaseDetailQuery(item.examCaseId)
  const checkInMutation = useCheckInCorporateCaseMutation(contractId)

  const [historyDraft, setHistoryDraft] = useState<MedicalHistoryPayloadDto | null>(null)
  const [submitError, setSubmitError] = useState<string | null>(null)

  const activeHistory =
    historyDraft ??
    (detailQuery.data?.medicalHistoryJson
      ? parseMedicalHistoryJson(detailQuery.data.medicalHistoryJson)
      : createDefaultMedicalHistory())

  const handleConfirmCheckIn = async () => {
    setSubmitError(null)
    try {
      await checkInMutation.mutateAsync({
        examCaseId: item.examCaseId,
        payload: {
          medicalHistory: normalizeMedicalHistoryForGender(activeHistory, item.gender),
          portraitImageUrl: detailQuery.data?.portraitImageUrl ?? null,
        },
      })

      toast.success(
        `Đã Check-in "${item.fullName}" (${item.caseCode}) — Mở khóa khám và ghi nhận công nợ đoàn.`,
      )
      onClose()
    } catch (err: unknown) {
      setSubmitError(extractApiErrorMessage(err, 'Không thể xác nhận check-in nhân sự đoàn.'))
    }
  }

  return (
    <Modal
      isOpen
      variant="drawer"
      size="2xl"
      onClose={onClose}
      title={`Check-in Khám đoàn — ${item.fullName}`}
      description={`Mã hồ sơ ${item.caseCode} · Xác nhận hành chính & tiền sử 22 câu Mẫu số 03`}
      preventClose={checkInMutation.isPending}
      footer={
        <>
          <Button variant="outline" onClick={onClose} disabled={checkInMutation.isPending}>
            Đóng
          </Button>
          <Button
            variant="primary"
            isLoading={checkInMutation.isPending}
            leftIcon={<CheckCircle2 className="h-4 w-4" />}
            onClick={() => void handleConfirmCheckIn()}
          >
            Xác nhận Check-in &amp; Mở khám
          </Button>
        </>
      }
    >
      <div className="space-y-4">
        {submitError && (
          <Alert variant="error" title="Không thể Check-in">
            {submitError}
          </Alert>
        )}

        {/* Employee Summary */}
        <div className="grid grid-cols-1 divide-y divide-slate-200 rounded-md border border-[#E2E8F0] bg-[#FAFBFC] text-[12.5px] sm:grid-cols-3 sm:divide-x sm:divide-y-0">
          <div className="px-3.5 py-2.5">
            <p className="text-[11px] text-slate-500">Họ tên / Giới tính</p>
            <p className="mt-0.5 font-semibold text-slate-900">
              {item.fullName} · {PATIENT_GENDER_LABELS[item.gender]}
            </p>
          </div>
          <div className="px-3.5 py-2.5">
            <p className="text-[11px] text-slate-500">CCCD / Ngày sinh</p>
            <p className="mt-0.5 font-mono font-medium text-slate-900 tabular-nums">
              {item.citizenId} · {formatDate(item.dateOfBirth)}
            </p>
          </div>
          <div className="px-3.5 py-2.5">
            <p className="text-[11px] text-slate-500">Gói khám (Công nợ đoàn)</p>
            <p className="mt-0.5 font-mono font-semibold text-[#0F766E] tabular-nums">
              {formatCurrencyVnd(item.packagePriceSnapshot)}
            </p>
          </div>
        </div>

        <Alert variant="info">
          Khi xác nhận Check-in, hồ sơ tự động chuyển{' '}
          <span className="font-mono">REGISTERED → IN_PROGRESS</span> và ghi nhận biên nhận công
          nợ hợp đồng đoàn (<strong>CONTRACT_DEBT</strong>).
        </Alert>

        {detailQuery.isLoading ? (
          <PageLoader message="Đang tải dữ liệu tiền sử của nhân sự..." />
        ) : (
          <MedicalHistoryForm
            value={activeHistory}
            onChange={(next) => setHistoryDraft(next)}
            patientGender={item.gender}
            compact
          />
        )}
      </div>
    </Modal>
  )
}

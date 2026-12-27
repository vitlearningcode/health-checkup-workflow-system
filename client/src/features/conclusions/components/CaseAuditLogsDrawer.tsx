import { extractApiErrorMessage } from '../../../shared/api/problemDetails'
import { Alert, Button, Modal, PageLoader } from '../../../shared/components/ui'
import {
  HEALTH_CLASSIFICATION_LABELS,
  formatConclusionVersionLabel,
  formatRuntimeClinicalText,
  getAuditActionLabel,
  getAuditEntityLabel,
  getExamCaseStatusLabel,
  getRoleLabel,
  type HealthClassification,
} from '../../../shared/constants/domain'
import { formatCurrencyVnd, formatDateTimeSeconds } from '../../../shared/utils/format'
import { useExamCaseAuditLogsQuery } from '../hooks'
import type { ExamCaseAuditLogDto } from '../types'

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}

function summarizeSnapshot(rawJson: string | null): string[] {
  if (!rawJson || rawJson.trim() === '') {
    return []
  }

  try {
    const parsed: unknown = JSON.parse(rawJson)
    if (!isRecord(parsed)) {
      return []
    }

    const parts: string[] = []

    if (typeof parsed.status === 'string') {
      parts.push(`Trạng thái: ${getExamCaseStatusLabel(parsed.status)}`)
    }
    if (typeof parsed.versionNo === 'number') {
      parts.push(formatConclusionVersionLabel(parsed.versionNo))
    } else if (typeof parsed.previousVersionNo === 'number') {
      parts.push(`Bản trước: ${formatConclusionVersionLabel(parsed.previousVersionNo)}`)
    }
    if (
      typeof parsed.finalClassification === 'number' &&
      parsed.finalClassification >= 1 &&
      parsed.finalClassification <= 5
    ) {
      parts.push(
        `Phân loại: ${HEALTH_CLASSIFICATION_LABELS[parsed.finalClassification as HealthClassification]}`,
      )
    }
    if (
      typeof parsed.previousFinalClassification === 'number' &&
      parsed.previousFinalClassification >= 1 &&
      parsed.previousFinalClassification <= 5
    ) {
      parts.push(
        `Phân loại trước: ${HEALTH_CLASSIFICATION_LABELS[parsed.previousFinalClassification as HealthClassification]}`,
      )
    }
    if (
      typeof parsed.suggestedClassification === 'number' &&
      parsed.suggestedClassification >= 1 &&
      parsed.suggestedClassification <= 5
    ) {
      parts.push(
        `Gợi ý: ${HEALTH_CLASSIFICATION_LABELS[parsed.suggestedClassification as HealthClassification]}`,
      )
    }
    if (typeof parsed.heightCm === 'number' || typeof parsed.weightKg === 'number') {
      const h = typeof parsed.heightCm === 'number' ? `${parsed.heightCm} cm` : '—'
      const w = typeof parsed.weightKg === 'number' ? `${parsed.weightKg} kg` : '—'
      parts.push(`Thể lực: ${h} / ${w}`)
    }
    if (typeof parsed.systolicBp === 'number' && typeof parsed.diastolicBp === 'number') {
      parts.push(`HA: ${parsed.systolicBp}/${parsed.diastolicBp} mmHg`)
    }
    if (typeof parsed.amount === 'number') {
      parts.push(`Số tiền: ${formatCurrencyVnd(parsed.amount)}`)
    }
    if (typeof parsed.overrideReason === 'string' && parsed.overrideReason.trim() !== '') {
      parts.push(`Lý do điều chỉnh: ${parsed.overrideReason.trim()}`)
    }

    return parts
  } catch {
    return []
  }
}

function AuditLogItem({ log }: { log: ExamCaseAuditLogDto }) {
  const roleNames = log.actorRoles.map((r) => getRoleLabel(r)).join(', ')
  const beforeSummary = summarizeSnapshot(log.beforeSnapshot)
  const afterSummary = summarizeSnapshot(log.afterSnapshot)

  return (
    <li className="relative pb-5 pl-5 last:pb-0">
      <span
        aria-hidden="true"
        className="absolute top-1.5 left-0 h-2 w-2 rounded-full border border-[#0F766E] bg-white"
      />
      <div className="space-y-1.5 rounded-md border border-[#E2E8F0] bg-white px-3.5 py-2.5">
        <div className="flex flex-wrap items-baseline justify-between gap-2">
          <p className="text-[13px] font-semibold text-slate-900">
            {getAuditActionLabel(log.action)}
          </p>
          <span className="font-mono text-[11px] text-slate-500 tabular-nums">
            {formatDateTimeSeconds(log.occurredAt)}
          </span>
        </div>

        <p className="text-xs text-slate-600">
          <span className="font-medium text-slate-800">{roleNames || 'Người dùng hệ thống'}</span>
          <span className="mx-1.5 text-slate-300">·</span>
          <span>Phạm vi: {getAuditEntityLabel(log.entityName)}</span>
        </p>

        {log.reason && log.reason.trim() !== '' && (
          <p className="rounded-sm bg-[#FAFBFC] px-2.5 py-1.5 text-xs leading-relaxed text-slate-700">
            {formatRuntimeClinicalText(log.reason)}
          </p>
        )}

        {(beforeSummary.length > 0 || afterSummary.length > 0) && (
          <div className="space-y-1 border-t border-slate-100 pt-1.5 text-[11.5px] text-slate-600">
            {beforeSummary.length > 0 && (
              <p>
                <span className="font-medium text-slate-500">Trước thay đổi: </span>
                <span>{beforeSummary.join(' · ')}</span>
              </p>
            )}
            {afterSummary.length > 0 && (
              <p>
                <span className="font-medium text-[#0F766E]">Sau thay đổi: </span>
                <span className="text-slate-800">{afterSummary.join(' · ')}</span>
              </p>
            )}
          </div>
        )}
      </div>
    </li>
  )
}

export function CaseAuditLogsDrawer({
  isOpen,
  onClose,
  caseId,
  caseCode,
}: {
  isOpen: boolean
  onClose: () => void
  caseId: string
  caseCode: string
}) {
  const auditQuery = useExamCaseAuditLogsQuery(caseId, isOpen)
  const logs = auditQuery.data ?? []

  return (
    <Modal
      isOpen={isOpen}
      onClose={onClose}
      variant="drawer"
      size="lg"
      title={`Nhật ký hoạt động — ${caseCode}`}
      description="Dòng thời gian bất biến ghi nhận toàn bộ thao tác xử lý và ký duyệt trên hồ sơ"
      footer={
        <Button variant="outline" onClick={onClose}>
          Đóng
        </Button>
      }
    >
      {auditQuery.isLoading ? (
        <PageLoader message="Đang tải nhật ký hoạt động hồ sơ..." />
      ) : auditQuery.isError ? (
        <Alert
          variant="error"
          title="Không tải được nhật ký hoạt động"
          action={
            <Button variant="outline" size="xs" onClick={() => void auditQuery.refetch()}>
              Thử lại
            </Button>
          }
        >
          {extractApiErrorMessage(auditQuery.error)}
        </Alert>
      ) : logs.length === 0 ? (
        <p className="rounded-md border border-[#E2E8F0] bg-[#FAFBFC] px-4 py-6 text-center text-xs text-slate-500">
          Chưa có bản ghi nhật ký nào cho hồ sơ này.
        </p>
      ) : (
        <ol className="relative space-y-0 before:absolute before:top-2 before:bottom-2 before:left-[3.5px] before:w-px before:bg-slate-200">
          {logs.map((log) => (
            <AuditLogItem key={log.id} log={log} />
          ))}
        </ol>
      )}
    </Modal>
  )
}

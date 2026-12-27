import { Download, ExternalLink } from 'lucide-react'
import { useState } from 'react'
import { extractApiErrorMessage } from '../../../shared/api/problemDetails'
import {
  Badge,
  Button,
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
  useToast,
} from '../../../shared/components/ui'
import {
  HEALTH_CLASSIFICATION_LABELS,
  formatConclusionVersionLabel,
  getHealthClassificationBadgeVariant,
  type HealthClassification,
} from '../../../shared/constants/domain'
import { formatDateTime } from '../../../shared/utils/format'
import { downloadMau03Pdf } from '../api'
import type { ConclusionVersionDto } from '../types'

export function ConclusionVersionsPanel({
  caseCode,
  versions,
}: {
  caseCode: string
  versions: readonly ConclusionVersionDto[]
}) {
  const toast = useToast()
  const [busyKey, setBusyKey] = useState<string | null>(null)

  const handleExport = async (version: ConclusionVersionDto, mode: 'download' | 'preview') => {
    const key = `${version.id}:${mode}`
    setBusyKey(key)
    try {
      await downloadMau03Pdf(version.examCaseId, {
        versionId: version.id,
        caseCode,
        versionNo: version.versionNo,
        mode,
      })
      if (mode === 'download') {
        toast.success(`Đã tải PDF ${formatConclusionVersionLabel(version.versionNo)}.`)
      }
    } catch (err: unknown) {
      toast.error(extractApiErrorMessage(err, 'Không thể xuất tệp PDF của phiên bản này.'))
    } finally {
      setBusyKey(null)
    }
  }

  return (
    <Card>
      <CardHeader>
        <div>
          <CardTitle>Lịch sử phiên bản ({versions.length})</CardTitle>
          <CardDescription>Lưu giữ nguyên vẹn mọi bản kết luận đã ký</CardDescription>
        </div>
      </CardHeader>

      {versions.length === 0 ? (
        <CardContent className="py-3.5 text-xs text-slate-500">
          Chưa có phiên bản kết luận nào được ký.
        </CardContent>
      ) : (
        <ul className="divide-y divide-slate-100">
          {versions.map((v) => (
            <li key={v.id} className="space-y-2 px-4 py-3 text-xs">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <div className="flex flex-wrap items-center gap-1.5">
                  <span className="font-semibold text-slate-900">
                    {formatConclusionVersionLabel(v.versionNo)}
                  </span>
                  {v.isCurrent ? (
                    <Badge variant="teal">Bản hiện hành</Badge>
                  ) : (
                    <Badge variant="retired">Bản lưu lịch sử</Badge>
                  )}
                </div>
                {v.finalClassification &&
                  v.finalClassification >= 1 &&
                  v.finalClassification <= 5 && (
                    <Badge variant={getHealthClassificationBadgeVariant(v.finalClassification)}>
                      {HEALTH_CLASSIFICATION_LABELS[v.finalClassification as HealthClassification]}
                    </Badge>
                  )}
              </div>

              <div className="space-y-0.5 text-[11.5px] text-slate-500">
                <p>
                  Bác sĩ: <span className="font-medium text-slate-700">{v.concludedByName ?? '—'}</span>
                  {v.concludedByLicenseNumber ? ` (${v.concludedByLicenseNumber})` : ''}
                </p>
                <p className="font-mono tabular-nums">{formatDateTime(v.concludedAt)}</p>
              </div>

              {v.amendmentReason && (
                <p className="rounded-sm border border-[#FDE68A] bg-[#FFFBEB] px-2.5 py-1.5 text-[11.5px] text-slate-800">
                  <span className="font-semibold text-[#B45309]">Lý do đính chính: </span>
                  {v.amendmentReason}
                </p>
              )}

              {v.overrideReason && (
                <p className="rounded-sm border border-slate-200 bg-[#FAFBFC] px-2.5 py-1.5 text-[11.5px] text-slate-700">
                  <span className="font-semibold text-slate-800">Lý do điều chỉnh: </span>
                  {v.overrideReason}
                </p>
              )}

              <div className="flex items-center gap-2 pt-0.5">
                <Button
                  variant="outline"
                  size="xs"
                  isLoading={busyKey === `${v.id}:preview`}
                  disabled={busyKey !== null}
                  leftIcon={<ExternalLink className="h-3 w-3" />}
                  onClick={() => void handleExport(v, 'preview')}
                >
                  Xem PDF
                </Button>
                <Button
                  variant="outline"
                  size="xs"
                  isLoading={busyKey === `${v.id}:download`}
                  disabled={busyKey !== null}
                  leftIcon={<Download className="h-3 w-3" />}
                  onClick={() => void handleExport(v, 'download')}
                >
                  Tải PDF
                </Button>
              </div>
            </li>
          ))}
        </ul>
      )}
    </Card>
  )
}

import { AlertTriangle, ArrowLeft, ClipboardList } from 'lucide-react'
import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { Badge } from '../ui'
import {
  getExamCaseStatusBadgeVariant,
  getExamCaseStatusLabel,
  getExamModeLabel,
  getExamPurposeLabel,
} from '../../constants/domain'
import { calculateAgeYears } from '../../utils/format'
import { cn } from '../../utils/cn'

export interface StickyPatientContextBarProps {
  backTo?: string
  backLabel?: string
  patientFullName: string
  dateOfBirth: string | null | undefined
  gender: 'MALE' | 'FEMALE' | string
  caseCode: string
  citizenId: string
  purposeType: string
  examMode?: string
  servicePackageName?: string | null
  status: string
  positiveHistoryCount?: number
  onQuickHistoryClick?: () => void
  actions?: ReactNode
  className?: string
}

export function StickyPatientContextBar({
  backTo,
  backLabel = 'Quay lại hàng đợi',
  patientFullName,
  dateOfBirth,
  gender,
  caseCode,
  citizenId,
  purposeType,
  examMode,
  servicePackageName,
  status,
  positiveHistoryCount = 0,
  onQuickHistoryClick,
  actions,
  className,
}: StickyPatientContextBarProps) {
  const age = calculateAgeYears(dateOfBirth)
  const genderLabel = gender === 'FEMALE' ? 'Nữ' : 'Nam'
  const hasHistoryWarning = positiveHistoryCount > 0

  return (
    <div
      className={cn(
        'sticky top-[52px] z-20 -mx-4 -mt-5 border-b border-[#E2E8F0] bg-white px-4 py-2.5 sm:-mx-6 sm:px-6',
        className,
      )}
    >
      <div className="mx-auto flex max-w-[1400px] flex-wrap items-center justify-between gap-x-4 gap-y-2">
        <div className="min-w-0 flex-1 space-y-1">
          <div className="flex flex-wrap items-center gap-x-2.5 gap-y-1">
            {backTo && (
              <Link
                to={backTo}
                className="inline-flex items-center gap-1 rounded-sm border border-[#E2E8F0] bg-[#FAFBFC] px-2 py-0.5 text-[11.5px] font-medium text-slate-600 transition-colors hover:border-slate-300 hover:text-[#0F766E]"
              >
                <ArrowLeft className="h-3 w-3" />
                {backLabel}
              </Link>
            )}
            <h1 className="truncate text-[16px] leading-tight font-bold tracking-tight text-slate-900">
              {patientFullName}
            </h1>
            <span className="text-xs text-slate-500">
              {genderLabel}
              {age !== null ? ` · ${age} tuổi` : ''}
            </span>
            <Badge variant={getExamCaseStatusBadgeVariant(status)} withDot>
              {getExamCaseStatusLabel(status)}
            </Badge>
            {onQuickHistoryClick &&
              (hasHistoryWarning ? (
                <button
                  type="button"
                  onClick={onQuickHistoryClick}
                  className="inline-flex items-center gap-1 rounded-sm border border-[#FDE68A] bg-[#FFFBEB] px-2 py-0.5 text-[11.5px] font-medium text-[#B45309] transition-colors hover:bg-amber-100/70"
                >
                  <AlertTriangle className="h-3 w-3 shrink-0" />
                  <span>! Tiền sử lưu ý ({positiveHistoryCount})</span>
                </button>
              ) : (
                <button
                  type="button"
                  onClick={onQuickHistoryClick}
                  className="inline-flex items-center gap-1 rounded-sm border border-[#E2E8F0] bg-[#FAFBFC] px-2 py-0.5 text-[11.5px] font-medium text-slate-600 transition-colors hover:bg-slate-100 hover:text-slate-900"
                >
                  <ClipboardList className="h-3 w-3 shrink-0" />
                  <span>Xem tiền sử</span>
                </button>
              ))}
          </div>

          <div className="flex flex-wrap items-center gap-x-2 gap-y-0.5 text-xs text-slate-500">
            <span className="font-mono font-semibold text-slate-800 tabular-nums [font-variant-numeric:lining-nums_tabular-nums]">
              {caseCode}
            </span>
            <span className="text-slate-300">·</span>
            <span>
              CCCD:{' '}
              <span className="font-mono text-slate-700 tabular-nums [font-variant-numeric:lining-nums_tabular-nums]">
                {citizenId}
              </span>
            </span>
            <span className="text-slate-300">·</span>
            <span>{getExamPurposeLabel(purposeType)}</span>
            {examMode && (
              <>
                <span className="text-slate-300">·</span>
                <span>{getExamModeLabel(examMode)}</span>
              </>
            )}
            {servicePackageName && (
              <>
                <span className="text-slate-300">·</span>
                <span className="truncate text-slate-700">{servicePackageName}</span>
              </>
            )}
          </div>
        </div>

        {actions && <div className="flex shrink-0 flex-wrap items-center gap-2">{actions}</div>}
      </div>
    </div>
  )
}

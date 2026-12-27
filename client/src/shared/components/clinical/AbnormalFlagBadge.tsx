import { cn } from '../../utils/cn'

export interface AbnormalFlagBadgeProps {
  flag: string | null | undefined
  showNormalText?: boolean
  className?: string
}

export function AbnormalFlagBadge({
  flag,
  showNormalText = false,
  className,
}: AbnormalFlagBadgeProps) {
  const normalized = flag?.trim().toUpperCase() ?? ''

  if (!normalized || normalized === 'NORMAL') {
    if (!showNormalText) {
      return null
    }
    return <span className={cn('text-xs text-slate-500', className)}>Bình thường</span>
  }

  let styleClass = 'border-[#FECDD3] bg-[#FFF1F2] text-[#BE123C]'
  let label = '! Bất thường'

  switch (normalized) {
    case 'LOW':
      styleClass = 'border-[#FDE68A] bg-[#FFFBEB] text-[#B45309]'
      label = '↓ Thấp'
      break
    case 'HIGH':
      styleClass = 'border-[#FECDD3] bg-[#FFF1F2] text-[#BE123C]'
      label = '↑ Cao'
      break
    case 'CRITICAL':
      styleClass = 'border-[#FDA4AF] bg-[#FFF1F2] font-semibold text-[#9F1239]'
      label = '!! Nguy kịch'
      break
    case 'ABNORMAL':
    default:
      styleClass = 'border-[#FECDD3] bg-[#FFF1F2] text-[#BE123C]'
      label = '! Bất thường'
      break
  }

  return (
    <span
      className={cn(
        'inline-flex items-center rounded-sm border px-1.5 py-0.5 text-[11.5px] leading-tight font-medium whitespace-nowrap',
        styleClass,
        className,
      )}
    >
      {label}
    </span>
  )
}

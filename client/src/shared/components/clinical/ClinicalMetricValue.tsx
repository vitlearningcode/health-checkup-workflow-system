import { cn } from '../../utils/cn'

export interface ClinicalMetricValueProps {
  value: string | number | null | undefined
  unit?: string | null
  className?: string
  valueClassName?: string
  unitClassName?: string
  emptyText?: string
}

export function ClinicalMetricValue({
  value,
  unit,
  className,
  valueClassName,
  unitClassName,
  emptyText = '—',
}: ClinicalMetricValueProps) {
  if (value === null || value === undefined || String(value).trim() === '') {
    return <span className={cn('text-slate-400', className)}>{emptyText}</span>
  }

  return (
    <span className={cn('inline-flex items-baseline whitespace-nowrap', className)}>
      <span
        className={cn(
          'font-mono font-semibold tabular-nums [font-variant-numeric:lining-nums_tabular-nums]',
          valueClassName,
        )}
      >
        {value}
      </span>
      {unit && unit.trim() !== '' && (
        <span className={cn('ml-1 font-sans text-[11px] font-normal text-slate-500', unitClassName)}>
          {unit}
        </span>
      )}
    </span>
  )
}

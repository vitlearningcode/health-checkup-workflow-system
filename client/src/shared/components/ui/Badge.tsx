import type { HTMLAttributes } from 'react'
import { cn } from '../../utils/cn'

export type BadgeVariant =
  | 'active'
  | 'draft'
  | 'retired'
  | 'danger'
  | 'teal'
  | 'neutral'

export interface BadgeProps extends HTMLAttributes<HTMLSpanElement> {
  variant?: BadgeVariant
  withDot?: boolean
}

const variantClasses: Record<BadgeVariant, string> = {
  active: 'border-emerald-200 bg-emerald-50/80 text-emerald-800',
  draft: 'border-amber-200 bg-amber-50/80 text-amber-800',
  retired: 'border-slate-200 bg-slate-100/80 text-slate-600',
  danger: 'border-red-200 bg-red-50/80 text-red-700',
  teal: 'border-teal-200 bg-[#F0FDFA] text-[#0F766E]',
  neutral: 'border-slate-200 bg-[#FAFBFC] text-slate-700',
}

const dotClasses: Record<BadgeVariant, string> = {
  active: 'bg-emerald-500',
  draft: 'bg-amber-500',
  retired: 'bg-slate-400',
  danger: 'bg-red-500',
  teal: 'bg-[#0F766E]',
  neutral: 'bg-slate-400',
}

export function Badge({
  className,
  variant = 'neutral',
  withDot = false,
  children,
  ...props
}: BadgeProps) {
  return (
    <span
      className={cn(
        'inline-flex items-center gap-1.5 rounded-sm border px-2 py-0.5 text-[11.5px] font-medium whitespace-nowrap',
        variantClasses[variant],
        className,
      )}
      {...props}
    >
      {withDot && (
        <span
          aria-hidden="true"
          className={cn('h-1.5 w-1.5 shrink-0 rounded-full', dotClasses[variant])}
        />
      )}
      {children}
    </span>
  )
}

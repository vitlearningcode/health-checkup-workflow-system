import type { HTMLAttributes } from 'react'
import { cn } from '../../utils/cn'

export type BadgeVariant =
  | 'active'
  | 'draft'
  | 'retired'
  | 'danger'
  | 'teal'
  | 'info'
  | 'purple'

export interface BadgeProps extends HTMLAttributes<HTMLSpanElement> {
  variant?: BadgeVariant
}

const variantClasses: Record<BadgeVariant, string> = {
  active: 'bg-emerald-50 text-emerald-800 border-emerald-200',
  draft: 'bg-amber-50 text-amber-800 border-amber-200',
  retired: 'bg-slate-100 text-slate-600 border-slate-200',
  danger: 'bg-rose-50 text-rose-700 border-rose-200',
  teal: 'bg-teal-50 text-teal-800 border-teal-200',
  info: 'bg-sky-50 text-sky-800 border-sky-200',
  purple: 'bg-indigo-50 text-indigo-800 border-indigo-200',
}

export function Badge({ className, variant = 'retired', children, ...props }: BadgeProps) {
  return (
    <span
      className={cn(
        'inline-flex items-center gap-1 rounded-md border px-2 py-0.5 text-xs font-medium whitespace-nowrap',
        variantClasses[variant],
        className,
      )}
      {...props}
    >
      {children}
    </span>
  )
}

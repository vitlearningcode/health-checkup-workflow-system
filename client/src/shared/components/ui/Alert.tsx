import { AlertCircle, AlertTriangle, CheckCircle2, Info } from 'lucide-react'
import type { ReactNode } from 'react'
import { cn } from '../../utils/cn'

export type AlertVariant = 'info' | 'success' | 'warning' | 'error'

export interface AlertProps {
  variant?: AlertVariant
  title?: string
  children: ReactNode
  action?: ReactNode
  className?: string
}

const variantConfig: Record<
  AlertVariant,
  { container: string; icon: typeof Info; iconClass: string }
> = {
  info: {
    container: 'border-[#E2E8F0] bg-[#F8FAFC] text-slate-800',
    icon: Info,
    iconClass: 'text-[#0F766E]',
  },
  success: {
    container: 'border-emerald-200 bg-emerald-50/70 text-emerald-950',
    icon: CheckCircle2,
    iconClass: 'text-emerald-700',
  },
  warning: {
    container: 'border-amber-200 bg-amber-50/70 text-amber-950',
    icon: AlertTriangle,
    iconClass: 'text-amber-700',
  },
  error: {
    container: 'border-red-200 bg-red-50/80 text-red-950',
    icon: AlertCircle,
    iconClass: 'text-red-600',
  },
}

export function Alert({
  variant = 'info',
  title,
  children,
  action,
  className,
}: AlertProps) {
  const cfg = variantConfig[variant]
  const Icon = cfg.icon

  return (
    <div
      role="alert"
      className={cn(
        'flex flex-wrap items-start justify-between gap-3 rounded-md border px-3.5 py-2.5 text-[13px]',
        cfg.container,
        className,
      )}
    >
      <div className="flex min-w-0 flex-1 items-start gap-2.5">
        <Icon className={cn('mt-0.5 h-4 w-4 shrink-0', cfg.iconClass)} />
        <div className="min-w-0 flex-1 space-y-0.5">
          {title && <p className="font-semibold text-slate-900">{title}</p>}
          <div className="text-xs leading-relaxed text-current/90">{children}</div>
        </div>
      </div>
      {action && <div className="shrink-0">{action}</div>}
    </div>
  )
}

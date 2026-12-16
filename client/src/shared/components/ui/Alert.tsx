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
    container: 'border-teal-200 bg-teal-50/70 text-teal-950',
    icon: Info,
    iconClass: 'text-teal-700',
  },
  success: {
    container: 'border-emerald-200 bg-emerald-50/80 text-emerald-950',
    icon: CheckCircle2,
    iconClass: 'text-emerald-700',
  },
  warning: {
    container: 'border-amber-300 bg-amber-50/90 text-amber-950',
    icon: AlertTriangle,
    iconClass: 'text-amber-700',
  },
  error: {
    container: 'border-rose-200 bg-rose-50/90 text-rose-950',
    icon: AlertCircle,
    iconClass: 'text-rose-600',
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
        'flex flex-wrap items-start justify-between gap-3 rounded-lg border px-3.5 py-3 text-sm',
        cfg.container,
        className,
      )}
    >
      <div className="flex min-w-0 flex-1 items-start gap-3">
        <Icon className={cn('mt-0.5 h-4 w-4 shrink-0', cfg.iconClass)} />
        <div className="min-w-0 flex-1 space-y-0.5">
          {title && <p className="font-semibold">{title}</p>}
          <div className="text-xs leading-relaxed opacity-95">{children}</div>
        </div>
      </div>
      {action && <div className="shrink-0">{action}</div>}
    </div>
  )
}

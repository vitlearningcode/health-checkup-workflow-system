import { AlertCircle, AlertTriangle, CheckCircle2, Info, X } from 'lucide-react'
import { useCallback, useMemo, useState, type ReactNode } from 'react'
import { cn } from '../../utils/cn'
import {
  ToastContext,
  type ToastContextValue,
  type ToastItem,
  type ToastVariant,
} from './toastContext'

const variantStyles: Record<
  ToastVariant,
  { box: string; icon: typeof CheckCircle2; iconColor: string }
> = {
  success: {
    box: 'border-emerald-200 bg-white text-slate-900',
    icon: CheckCircle2,
    iconColor: 'text-emerald-600',
  },
  error: {
    box: 'border-rose-200 bg-white text-slate-900',
    icon: AlertCircle,
    iconColor: 'text-rose-600',
  },
  warning: {
    box: 'border-amber-300 bg-white text-slate-900',
    icon: AlertTriangle,
    iconColor: 'text-amber-600',
  },
  info: {
    box: 'border-teal-200 bg-white text-slate-900',
    icon: Info,
    iconColor: 'text-teal-700',
  },
}

let toastSequence = 0

export function ToastProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<ToastItem[]>([])

  const dismiss = useCallback((id: string) => {
    setToasts((prev) => prev.filter((t) => t.id !== id))
  }, [])

  const showToast = useCallback(
    (item: Omit<ToastItem, 'id'>, durationMs = 4500) => {
      toastSequence += 1
      const id = `toast-${Date.now()}-${toastSequence}`
      setToasts((prev) => [...prev.slice(-4), { ...item, id }])
      window.setTimeout(() => {
        dismiss(id)
      }, durationMs)
    },
    [dismiss],
  )

  const value = useMemo<ToastContextValue>(
    () => ({
      showToast,
      success: (message, title) => showToast({ variant: 'success', message, title }),
      error: (message, title) => showToast({ variant: 'error', message, title }, 6000),
      warning: (message, title) => showToast({ variant: 'warning', message, title }, 5000),
      info: (message, title) => showToast({ variant: 'info', message, title }),
    }),
    [showToast],
  )

  return (
    <ToastContext.Provider value={value}>
      {children}
      <div
        aria-live="polite"
        className="pointer-events-none fixed right-4 bottom-4 z-[80] flex w-full max-w-sm flex-col gap-2.5"
      >
        {toasts.map((t) => {
          const cfg = variantStyles[t.variant]
          const Icon = cfg.icon
          return (
            <div
              key={t.id}
              role="status"
              className={cn(
                'pointer-events-auto flex items-start gap-3 rounded-xl border p-3.5 shadow-lg transition-all',
                cfg.box,
              )}
            >
              <Icon className={cn('mt-0.5 h-5 w-5 shrink-0', cfg.iconColor)} />
              <div className="min-w-0 flex-1">
                {t.title && <p className="text-xs font-semibold text-slate-900">{t.title}</p>}
                <p className="text-xs leading-relaxed text-slate-700">{t.message}</p>
              </div>
              <button
                type="button"
                aria-label="Đóng thông báo"
                onClick={() => dismiss(t.id)}
                className="rounded-md p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-600"
              >
                <X className="h-3.5 w-3.5" />
              </button>
            </div>
          )
        })}
      </div>
    </ToastContext.Provider>
  )
}

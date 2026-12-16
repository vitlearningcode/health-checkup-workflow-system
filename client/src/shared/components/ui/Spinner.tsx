import { Loader2 } from 'lucide-react'
import { cn } from '../../utils/cn'

export interface SpinnerProps {
  className?: string
  size?: 'sm' | 'md' | 'lg'
}

const sizeClasses: Record<NonNullable<SpinnerProps['size']>, string> = {
  sm: 'h-4 w-4',
  md: 'h-6 w-6',
  lg: 'h-8 w-8',
}

export function Spinner({ className, size = 'md' }: SpinnerProps) {
  return (
    <Loader2
      aria-label="Đang tải"
      className={cn('animate-spin text-teal-700', sizeClasses[size], className)}
    />
  )
}

export function PageLoader({ message = 'Đang tải dữ liệu hệ thống...' }: { message?: string }) {
  return (
    <div className="flex min-h-[280px] flex-col items-center justify-center gap-3 rounded-md border border-[#E2E8F0] bg-white p-8 text-center">
      <Spinner size="lg" />
      <p className="text-[13px] font-medium text-slate-600">{message}</p>
    </div>
  )
}

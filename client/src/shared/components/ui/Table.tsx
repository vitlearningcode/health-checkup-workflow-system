import { Inbox } from 'lucide-react'
import type { HTMLAttributes, ReactNode, TdHTMLAttributes, ThHTMLAttributes } from 'react'
import { cn } from '../../utils/cn'

export function Table({ className, children, ...props }: HTMLAttributes<HTMLTableElement>) {
  return (
    <div className="w-full overflow-x-auto">
      <table
        className={cn('w-full border-collapse text-left text-[13px]', className)}
        {...props}
      >
        {children}
      </table>
    </div>
  )
}

export function TableHeader({
  className,
  children,
  ...props
}: HTMLAttributes<HTMLTableSectionElement>) {
  return (
    <thead
      className={cn(
        'border-b border-[#E2E8F0] bg-[#F8FAFC] text-[11px] font-semibold tracking-wider text-slate-500 uppercase',
        className,
      )}
      {...props}
    >
      {children}
    </thead>
  )
}

export function TableBody({
  className,
  children,
  ...props
}: HTMLAttributes<HTMLTableSectionElement>) {
  return (
    <tbody className={cn('divide-y divide-slate-100 bg-white', className)} {...props}>
      {children}
    </tbody>
  )
}

export function TableRow({
  className,
  children,
  ...props
}: HTMLAttributes<HTMLTableRowElement>) {
  return (
    <tr
      className={cn('transition-colors hover:bg-slate-50/80', className)}
      {...props}
    >
      {children}
    </tr>
  )
}

export function TableHead({
  className,
  children,
  ...props
}: ThHTMLAttributes<HTMLTableCellElement>) {
  return (
    <th
      className={cn('px-2.5 py-2 font-semibold whitespace-nowrap text-slate-500 2xl:px-3', className)}
      {...props}
    >
      {children}
    </th>
  )
}

export function TableCell({
  className,
  children,
  ...props
}: TdHTMLAttributes<HTMLTableCellElement>) {
  return (
    <td
      className={cn('px-2.5 py-2 align-middle text-[13px] leading-snug text-slate-700 2xl:px-3', className)}
      {...props}
    >
      {children}
    </td>
  )
}

export function EmptyTableState({
  colSpan,
  title = 'Không có dữ liệu phù hợp',
  description = 'Thử thay đổi bộ lọc hoặc từ khóa tìm kiếm.',
  action,
}: {
  colSpan: number
  title?: string
  description?: string
  action?: ReactNode
}) {
  return (
    <tr>
      <td colSpan={colSpan} className="px-4 py-9 text-center">
        <div className="mx-auto flex max-w-sm flex-col items-center gap-1.5">
          <div className="flex h-8 w-8 items-center justify-center rounded-md border border-slate-200 bg-slate-50 text-slate-400">
            <Inbox className="h-4 w-4" />
          </div>
          <p className="text-[13px] font-semibold text-slate-700">{title}</p>
          <p className="text-xs text-slate-500">{description}</p>
          {action && <div className="mt-2">{action}</div>}
        </div>
      </td>
    </tr>
  )
}

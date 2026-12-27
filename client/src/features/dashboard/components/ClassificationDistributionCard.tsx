import { ClinicalMetricValue } from '../../../shared/components/clinical'
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from '../../../shared/components/ui'
import { cn } from '../../../shared/utils/cn'
import type { ClassificationDistributionItemDto } from '../types'

interface BucketMeta {
  label: string
  barClass: string
  textClass: string
}

function getBucketMeta(bucket: string): BucketMeta {
  switch (bucket) {
    case 'CLASS_1':
      return {
        label: 'Loại I — Rất khỏe',
        barClass: 'bg-[#0F766E]',
        textClass: 'text-slate-800',
      }
    case 'CLASS_2':
      return {
        label: 'Loại II — Khỏe',
        barClass: 'bg-[#0D9488]',
        textClass: 'text-slate-800',
      }
    case 'CLASS_3':
      return {
        label: 'Loại III — Trung bình',
        barClass: 'bg-[#64748B]',
        textClass: 'text-slate-800',
      }
    case 'CLASS_4':
      return {
        label: 'Loại IV — Yếu',
        barClass: 'bg-[#D97706]',
        textClass: 'text-[#B45309]',
      }
    case 'CLASS_5':
      return {
        label: 'Loại V — Rất yếu',
        barClass: 'bg-[#BE123C]',
        textClass: 'text-[#BE123C]',
      }
    case 'ON_DEMAND':
    default:
      return {
        label: 'Khám theo yêu cầu',
        barClass: 'bg-[#94A3B8]',
        textClass: 'text-slate-600',
      }
  }
}

export function ClassificationDistributionCard({
  items,
}: {
  items: readonly ClassificationDistributionItemDto[]
}) {
  const total = items.reduce((sum, item) => sum + item.count, 0)

  return (
    <Card className="flex h-full flex-col">
      <CardHeader>
        <div>
          <CardTitle>Phân bố Phân loại Sức khỏe</CardTitle>
          <CardDescription>Cơ cấu kết quả trên các hồ sơ đã chốt kết luận</CardDescription>
        </div>
        <span className="font-mono text-xs text-slate-500 tabular-nums">{total} hồ sơ</span>
      </CardHeader>

      <CardContent className="flex-1 space-y-3">
        {items.map((item) => {
          const meta = getBucketMeta(item.bucket)
          const pct = total > 0 ? Math.round((item.count / total) * 1000) / 10 : 0
          const barWidth = total > 0 ? Math.max(item.count > 0 ? 2 : 0, (item.count / total) * 100) : 0

          return (
            <div key={item.bucket} className="space-y-1">
              <div className="flex items-baseline justify-between gap-2 text-xs">
                <span className={cn('font-medium', meta.textClass)}>{meta.label}</span>
                <div className="flex shrink-0 items-baseline gap-2">
                  <ClinicalMetricValue
                    value={item.count}
                    valueClassName={cn('text-xs', item.count > 0 ? meta.textClass : 'text-slate-400')}
                  />
                  <ClinicalMetricValue
                    value={pct.toFixed(1)}
                    unit="%"
                    className="w-12 justify-end"
                    valueClassName="text-[11.5px] font-normal text-slate-500"
                    unitClassName="ml-0.5 text-[10.5px]"
                  />
                </div>
              </div>
              <div className="h-2 w-full overflow-hidden rounded-sm bg-slate-100">
                <div
                  className={cn('h-full rounded-sm transition-all', meta.barClass)}
                  style={{ width: `${barWidth}%` }}
                />
              </div>
            </div>
          )
        })}
      </CardContent>
    </Card>
  )
}

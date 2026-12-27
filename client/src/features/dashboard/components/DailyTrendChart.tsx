import { useMemo, useState } from 'react'
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from '../../../shared/components/ui'
import { formatDate } from '../../../shared/utils/format'
import type { DailyVolumePointDto } from '../types'

const SVG_WIDTH = 680
const SVG_HEIGHT = 240
const PAD_LEFT = 36
const PAD_RIGHT = 16
const PAD_TOP = 16
const PAD_BOTTOM = 30
const CHART_W = SVG_WIDTH - PAD_LEFT - PAD_RIGHT
const CHART_H = SVG_HEIGHT - PAD_TOP - PAD_BOTTOM

function formatShortDay(isoDate: string): string {
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(isoDate.trim())
  if (match) {
    return `${match[3]}/${match[2]}`
  }
  return isoDate
}

export function DailyTrendChart({ points }: { points: readonly DailyVolumePointDto[] }) {
  const [hoveredIdx, setHoveredIdx] = useState<number | null>(null)

  const hasData = points.some((p) => p.registeredCount > 0 || p.concludedCount > 0)

  const geometry = useMemo(() => {
    const rawMax = points.reduce(
      (acc, p) => Math.max(acc, p.registeredCount, p.concludedCount),
      0,
    )
    const yMax = Math.max(4, Math.ceil(rawMax / 4) * 4)
    const ticks = [0, yMax / 4, yMax / 2, (yMax * 3) / 4, yMax]

    const count = points.length
    const getX = (idx: number) =>
      count <= 1 ? PAD_LEFT + CHART_W / 2 : PAD_LEFT + (idx / (count - 1)) * CHART_W
    const getY = (val: number) => PAD_TOP + CHART_H - (val / yMax) * CHART_H

    const regPath = points
      .map((p, idx) => `${idx === 0 ? 'M' : 'L'} ${getX(idx).toFixed(1)} ${getY(p.registeredCount).toFixed(1)}`)
      .join(' ')

    const conPath = points
      .map((p, idx) => `${idx === 0 ? 'M' : 'L'} ${getX(idx).toFixed(1)} ${getY(p.concludedCount).toFixed(1)}`)
      .join(' ')

    const conArea =
      count > 0
        ? `${conPath} L ${getX(count - 1).toFixed(1)} ${(PAD_TOP + CHART_H).toFixed(1)} L ${getX(0).toFixed(1)} ${(PAD_TOP + CHART_H).toFixed(1)} Z`
        : ''

    const maxLabels = 7
    const step = count <= maxLabels ? 1 : Math.ceil(count / (maxLabels - 1))

    return { yMax, ticks, getX, getY, regPath, conPath, conArea, step }
  }, [points])

  const hoveredPoint = hoveredIdx !== null ? points[hoveredIdx] : null

  return (
    <Card className="flex h-full flex-col">
      <CardHeader>
        <div>
          <CardTitle>Xu hướng tiếp nhận &amp; hoàn tất kết luận theo ngày</CardTitle>
          <CardDescription>So sánh lưu lượng hồ sơ đầu vào và hồ sơ đã khóa sổ</CardDescription>
        </div>
        <div className="flex shrink-0 items-center gap-3 text-[11.5px] text-slate-600">
          <span className="inline-flex items-center gap-1.5">
            <span className="h-2 w-2 rounded-full bg-[#94A3B8]" />
            Tiếp nhận
          </span>
          <span className="inline-flex items-center gap-1.5">
            <span className="h-2 w-2 rounded-full bg-[#0F766E]" />
            Đã kết luận
          </span>
        </div>
      </CardHeader>

      <CardContent className="flex flex-1 flex-col justify-center">
        {!hasData || points.length === 0 ? (
          <div className="flex h-[220px] items-center justify-center rounded-md border border-dashed border-[#E2E8F0] bg-[#FAFBFC] text-xs text-slate-500">
            Chưa có dữ liệu hồ sơ trong khoảng thời gian đã chọn.
          </div>
        ) : (
          <div className="relative w-full">
            <svg
              viewBox={`0 0 ${SVG_WIDTH} ${SVG_HEIGHT}`}
              className="h-auto w-full overflow-visible"
              role="img"
              aria-label="Biểu đồ xu hướng tiếp nhận và kết luận theo ngày"
              onMouseLeave={() => setHoveredIdx(null)}
            >
              {/* Horizontal Gridlines & Y Ticks */}
              {geometry.ticks.map((tick) => {
                const y = geometry.getY(tick)
                return (
                  <g key={tick}>
                    <line
                      x1={PAD_LEFT}
                      x2={SVG_WIDTH - PAD_RIGHT}
                      y1={y}
                      y2={y}
                      stroke="#F1F5F9"
                      strokeWidth="1"
                    />
                    <text
                      x={PAD_LEFT - 8}
                      y={y + 3.5}
                      textAnchor="end"
                      className="fill-slate-400 font-mono text-[10px]"
                    >
                      {Math.round(tick)}
                    </text>
                  </g>
                )
              })}

              {/* Baseline */}
              <line
                x1={PAD_LEFT}
                x2={SVG_WIDTH - PAD_RIGHT}
                y1={PAD_TOP + CHART_H}
                y2={PAD_TOP + CHART_H}
                stroke="#E2E8F0"
                strokeWidth="1"
              />

              {/* Subtle Area under Concluded */}
              {geometry.conArea && <path d={geometry.conArea} fill="#0F766E" fillOpacity="0.08" />}

              {/* Registered Line */}
              {points.length > 1 && (
                <path
                  d={geometry.regPath}
                  fill="none"
                  stroke="#94A3B8"
                  strokeWidth="2"
                  strokeLinecap="round"
                  strokeLinejoin="round"
                />
              )}

              {/* Concluded Line */}
              {points.length > 1 && (
                <path
                  d={geometry.conPath}
                  fill="none"
                  stroke="#0F766E"
                  strokeWidth="2"
                  strokeLinecap="round"
                  strokeLinejoin="round"
                />
              )}

              {/* Hover Vertical Guide */}
              {hoveredIdx !== null && (
                <line
                  x1={geometry.getX(hoveredIdx)}
                  x2={geometry.getX(hoveredIdx)}
                  y1={PAD_TOP}
                  y2={PAD_TOP + CHART_H}
                  stroke="#CBD5E1"
                  strokeWidth="1"
                  strokeDasharray="3 3"
                />
              )}

              {/* Data Dots & Invisible Hover Targets */}
              {points.map((p, idx) => {
                const x = geometry.getX(idx)
                const yReg = geometry.getY(p.registeredCount)
                const yCon = geometry.getY(p.concludedCount)
                const isHovered = hoveredIdx === idx
                const showLabel =
                  idx === 0 || idx === points.length - 1 || idx % geometry.step === 0
                const bandW =
                  points.length <= 1 ? CHART_W : Math.max(12, CHART_W / (points.length - 1))

                return (
                  <g key={p.date}>
                    <circle
                      cx={x}
                      cy={yReg}
                      r={isHovered ? 4 : points.length <= 14 ? 2.5 : 0}
                      fill="#94A3B8"
                      stroke="#FFFFFF"
                      strokeWidth="1.5"
                    />
                    <circle
                      cx={x}
                      cy={yCon}
                      r={isHovered ? 4 : points.length <= 14 ? 2.5 : 0}
                      fill="#0F766E"
                      stroke="#FFFFFF"
                      strokeWidth="1.5"
                    />
                    {showLabel && (
                      <text
                        x={x}
                        y={SVG_HEIGHT - 8}
                        textAnchor="middle"
                        className="fill-slate-400 font-mono text-[10px]"
                      >
                        {formatShortDay(p.date)}
                      </text>
                    )}
                    <rect
                      x={x - bandW / 2}
                      y={PAD_TOP}
                      width={bandW}
                      height={CHART_H + 10}
                      fill="transparent"
                      onMouseEnter={() => setHoveredIdx(idx)}
                    />
                  </g>
                )
              })}
            </svg>

            {hoveredPoint && hoveredIdx !== null && (
              <div
                className="pointer-events-none absolute top-2 z-10 rounded-md border border-[#E2E8F0] bg-white px-2.5 py-2 text-[11.5px]"
                style={{
                  left:
                    hoveredIdx > points.length * 0.65
                      ? undefined
                      : `${Math.min(80, Math.max(8, (geometry.getX(hoveredIdx) / SVG_WIDTH) * 100 + 2))}%`,
                  right:
                    hoveredIdx > points.length * 0.65
                      ? `${Math.max(4, 100 - (geometry.getX(hoveredIdx) / SVG_WIDTH) * 100 + 2)}%`
                      : undefined,
                }}
              >
                <p className="font-mono font-semibold text-slate-900 tabular-nums">
                  {formatDate(hoveredPoint.date)}
                </p>
                <div className="mt-1 space-y-0.5 text-slate-600">
                  <p className="flex items-center justify-between gap-4">
                    <span className="inline-flex items-center gap-1.5">
                      <span className="h-1.5 w-1.5 rounded-full bg-[#94A3B8]" />
                      Tiếp nhận
                    </span>
                    <span className="font-mono font-semibold text-slate-900 tabular-nums">
                      {hoveredPoint.registeredCount}
                    </span>
                  </p>
                  <p className="flex items-center justify-between gap-4">
                    <span className="inline-flex items-center gap-1.5">
                      <span className="h-1.5 w-1.5 rounded-full bg-[#0F766E]" />
                      Đã kết luận
                    </span>
                    <span className="font-mono font-semibold text-[#0F766E] tabular-nums">
                      {hoveredPoint.concludedCount}
                    </span>
                  </p>
                </div>
              </div>
            )}
          </div>
        )}
      </CardContent>
    </Card>
  )
}

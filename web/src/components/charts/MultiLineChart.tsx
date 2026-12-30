import { extentOf, linePath, scale } from './chartMath'

export interface Series {
  label: string
  ys: readonly (number | null)[]
  colorClass: string
}

interface MultiLineChartProps {
  title: string
  xs: readonly number[]
  series: readonly Series[]
  formatX: (x: number) => string
  height?: number
  /** Draw a dashed line at y = 0 (useful for form/TSB). */
  zeroLine?: boolean
}

const WIDTH = 800
const PAD_LEFT = 44
const PAD_BOTTOM = 24
const PAD_TOP = 8

/** Several series on one shared y axis (the PMC: fitness, fatigue, form). */
export function MultiLineChart({ title, xs, series, formatX, height = 260, zeroLine = false }: MultiLineChartProps) {
  const xExtent = extentOf(xs)
  const yExtent = extentOf(series.flatMap((s) => s.ys))
  if (!xExtent || !yExtent) return null

  const plotW = WIDTH - PAD_LEFT
  const plotH = height - PAD_BOTTOM - PAD_TOP
  const yTicks = [yExtent.min, (yExtent.min + yExtent.max) / 2, yExtent.max]
  const xTicks = [xExtent.min, (xExtent.min + xExtent.max) / 2, xExtent.max]
  const zeroVisible = zeroLine && yExtent.min < 0 && yExtent.max > 0

  return (
    <figure className="w-full">
      <figcaption className="mb-1 flex flex-wrap items-center gap-4 text-sm">
        <span className="font-semibold">{title}</span>
        {series.map((s) => (
          <span key={s.label} className={`flex items-center gap-1 ${s.colorClass}`}>
            <span className="inline-block h-0.5 w-4 bg-current" />
            <span className="text-base-content">{s.label}</span>
          </span>
        ))}
      </figcaption>
      <svg viewBox={`0 0 ${WIDTH} ${height}`} className="w-full" role="img" aria-label={title}>
        <g transform={`translate(${PAD_LEFT},${PAD_TOP})`}>
          {yTicks.map((t) => {
            const y = plotH - scale(t, yExtent, plotH)
            return (
              <g key={`y${t}`}>
                <line x1={0} x2={plotW} y1={y} y2={y} className="stroke-base-300" strokeDasharray="4 4" />
                <text x={-6} y={y + 4} textAnchor="end" className="fill-current text-[11px] opacity-60">
                  {Math.round(t)}
                </text>
              </g>
            )
          })}
          {zeroVisible && (
            <line
              x1={0}
              x2={plotW}
              y1={plotH - scale(0, yExtent, plotH)}
              y2={plotH - scale(0, yExtent, plotH)}
              className="stroke-base-content opacity-40"
              strokeDasharray="2 2"
            />
          )}
          {xTicks.map((t, i) => (
            <text
              key={`x${t}`}
              x={scale(t, xExtent, plotW)}
              y={plotH + 18}
              textAnchor={i === 0 ? 'start' : i === 2 ? 'end' : 'middle'}
              className="fill-current text-[11px] opacity-60"
            >
              {formatX(t)}
            </text>
          ))}
          {series.map((s) => (
            <path
              key={s.label}
              d={linePath(xs, s.ys, xExtent, yExtent, plotW, plotH)}
              fill="none"
              stroke="currentColor"
              strokeWidth={1.8}
              className={s.colorClass}
            />
          ))}
        </g>
      </svg>
    </figure>
  )
}

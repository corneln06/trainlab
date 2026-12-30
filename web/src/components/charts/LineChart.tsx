import { extentOf, linePath, scale } from './chartMath'

interface LineChartProps {
  title: string
  xs: readonly number[]
  ys: readonly (number | null | undefined)[]
  formatX: (x: number) => string
  formatY: (y: number) => string
  /** Tailwind text color class; the line uses currentColor. */
  colorClass?: string
  /** For pace: smaller numbers (faster) drawn higher. */
  invertY?: boolean
  height?: number
}

const WIDTH = 800
const PAD_LEFT = 64
const PAD_BOTTOM = 24
const PAD_TOP = 8

/** A small dependency-free SVG line chart, enough for per-activity graphs and the PMC. */
export function LineChart({
  title, xs, ys, formatX, formatY, colorClass = 'text-primary', invertY = false, height = 180,
}: LineChartProps) {
  const xExtent = extentOf(xs)
  const yExtent = extentOf(ys)
  if (!xExtent || !yExtent) return null

  const plotW = WIDTH - PAD_LEFT
  const plotH = height - PAD_BOTTOM - PAD_TOP
  const path = linePath(xs, ys, xExtent, yExtent, plotW, plotH, invertY)
  const yTicks = [yExtent.min, (yExtent.min + yExtent.max) / 2, yExtent.max]
  const xTicks = [xExtent.min, (xExtent.min + xExtent.max) / 2, xExtent.max]

  return (
    <figure className="w-full">
      <figcaption className="mb-1 text-sm font-semibold">{title}</figcaption>
      <svg viewBox={`0 0 ${WIDTH} ${height}`} className="w-full" role="img" aria-label={title}>
        <g transform={`translate(${PAD_LEFT},${PAD_TOP})`}>
          {yTicks.map((t) => {
            const scaled = scale(t, yExtent, plotH)
            const y = invertY ? scaled : plotH - scaled
            return (
              <g key={`y${t}`}>
                <line x1={0} x2={plotW} y1={y} y2={y} className="stroke-base-300" strokeDasharray="4 4" />
                <text x={-8} y={y + 4} textAnchor="end" className="fill-current text-[11px] opacity-60">
                  {formatY(t)}
                </text>
              </g>
            )
          })}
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
          <path d={path} fill="none" stroke="currentColor" strokeWidth={1.5} className={colorClass} />
        </g>
      </svg>
    </figure>
  )
}

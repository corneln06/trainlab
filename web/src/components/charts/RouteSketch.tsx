import { extentOf } from './chartMath'

/**
 * Draws a GPS track as a plain SVG line (no map tiles), with north up.
 * Longitude is scaled by cos(latitude) so the shape isn't stretched sideways.
 */
export function RouteSketch({ route, height = 260 }: { route: readonly [number, number][]; height?: number }) {
  if (route.length < 2) return null

  const meanLat = route.reduce((sum, [lat]) => sum + lat, 0) / route.length
  const k = Math.cos((meanLat * Math.PI) / 180)
  const xs = route.map(([, lon]) => lon * k)
  const ys = route.map(([lat]) => lat)
  const xe = extentOf(xs)!
  const ye = extentOf(ys)!

  const spanX = xe.max - xe.min
  const spanY = ye.max - ye.min
  const width = Math.max(1, (spanX / spanY) * height)

  const d = route
    .map(([lat, lon], i) => {
      const x = ((lon * k - xe.min) / spanX) * width
      const y = height - ((lat - ye.min) / spanY) * height
      return `${i === 0 ? 'M' : 'L'}${x.toFixed(1)},${y.toFixed(1)}`
    })
    .join('')

  return (
    <svg viewBox={`0 0 ${width} ${height}`} className="mx-auto max-h-72 w-full" role="img" aria-label="Route">
      <path d={d} fill="none" stroke="currentColor" strokeWidth={2} className="text-primary" />
    </svg>
  )
}

// Pure helpers behind the SVG charts, kept separate so they can be unit-tested.

export interface Extent {
  min: number
  max: number
}

/** Min/max of the non-null values, padded so a flat line isn't glued to the edge. */
export function extentOf(values: readonly (number | null | undefined)[]): Extent | null {
  const present = values.filter((v): v is number => v != null && Number.isFinite(v))
  if (present.length === 0) return null
  let min = Math.min(...present)
  let max = Math.max(...present)
  if (min === max) {
    min -= 1
    max += 1
  }
  const pad = (max - min) * 0.05
  return { min: min - pad, max: max + pad }
}

/** Maps a value from [min,max] to [0,size]. */
export function scale(value: number, extent: Extent, size: number): number {
  return ((value - extent.min) / (extent.max - extent.min)) * size
}

/**
 * Builds an SVG path. A null value lifts the pen, so gaps (no HR strap, paused GPS)
 * show as gaps instead of a line straight across.
 */
export function linePath(
  xs: readonly number[],
  ys: readonly (number | null | undefined)[],
  xExtent: Extent,
  yExtent: Extent,
  width: number,
  height: number,
  invertY = false,
): string {
  let path = ''
  let penDown = false
  for (let i = 0; i < xs.length; i++) {
    const y = ys[i]
    if (y == null || !Number.isFinite(y)) {
      penDown = false
      continue
    }
    const px = scale(xs[i], xExtent, width)
    const scaled = scale(y, yExtent, height)
    const py = invertY ? scaled : height - scaled
    path += `${penDown ? 'L' : 'M'}${px.toFixed(1)},${py.toFixed(1)}`
    penDown = true
  }
  return path
}

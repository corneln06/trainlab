// Types and pure helpers for the heatmap page (mirrors Maps/Routes/MapEndpoints.cs).

export interface HeatCell {
  lat: number
  lon: number
  count: number
}

export interface Heatmap {
  activities: number
  cells: HeatCell[]
}

/**
 * 0..1 intensity per cell. Log scale, because a street you run every day has
 * hundreds of points while a one-off route has one: linear would hide the one-offs.
 */
export function intensity(count: number, maxCount: number): number {
  if (maxCount <= 1) return 1
  return Math.log(count) / Math.log(maxCount) * 0.8 + 0.2
}

export function boundsOf(cells: readonly HeatCell[]): [[number, number], [number, number]] | null {
  if (cells.length === 0) return null
  const lats = cells.map((c) => c.lat)
  const lons = cells.map((c) => c.lon)
  return [
    [Math.min(...lats), Math.min(...lons)],
    [Math.max(...lats), Math.max(...lons)],
  ]
}

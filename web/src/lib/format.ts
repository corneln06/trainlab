// Display helpers shared by the activity, analytics and dashboard pages.

/** 3725 → "1:02:05", 305 → "5:05". */
export function formatDuration(totalSeconds: number): string {
  const s = Math.max(0, Math.round(totalSeconds))
  const hours = Math.floor(s / 3600)
  const minutes = Math.floor((s % 3600) / 60)
  const seconds = s % 60
  const mm = hours > 0 ? String(minutes).padStart(2, '0') : String(minutes)
  const ss = String(seconds).padStart(2, '0')
  return hours > 0 ? `${hours}:${mm}:${ss}` : `${mm}:${ss}`
}

/** 10250 → "10.25 km", 850 → "850 m". */
export function formatDistance(meters: number | null | undefined): string {
  if (meters == null) return '–'
  return meters >= 1000 ? `${(meters / 1000).toFixed(2)} km` : `${Math.round(meters)} m`
}

/** Pace in min/km from m/s: 3.333 → "5:00 /km". */
export function formatPace(metersPerSecond: number | null | undefined): string {
  if (!metersPerSecond || metersPerSecond <= 0) return '–'
  const secondsPerKm = 1000 / metersPerSecond
  return `${formatDuration(secondsPerKm)} /km`
}

/** 8.33 m/s → "30.0 km/h". */
export function formatSpeed(metersPerSecond: number | null | undefined): string {
  if (metersPerSecond == null) return '–'
  return `${(metersPerSecond * 3.6).toFixed(1)} km/h`
}

/** Runners think in pace, cyclists in speed. */
export function usesPace(sport: string): boolean {
  return ['Running', 'Walking', 'Hiking', 'Swimming'].includes(sport)
}

export function formatPaceOrSpeed(sport: string, metersPerSecond: number | null | undefined): string {
  return usesPace(sport) ? formatPace(metersPerSecond) : formatSpeed(metersPerSecond)
}

export function formatDateTime(iso: string): string {
  return new Date(iso).toLocaleString(undefined, {
    weekday: 'short', day: 'numeric', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit',
  })
}

/** "SubSport" names from FIT are PascalCase ("IndoorCycling") → "Indoor cycling". */
export function humanize(name: string | null | undefined): string {
  if (!name) return ''
  const spaced = name.replace(/([a-z])([A-Z])/g, '$1 $2').toLowerCase()
  return spaced.charAt(0).toUpperCase() + spaced.slice(1)
}

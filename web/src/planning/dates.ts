// Calendar days as "yyyy-mm-dd" strings in the browser's local time. Plain strings avoid the
// classic bug of a Date at midnight UTC showing up as the previous day.

export function toIsoDate(date: Date): string {
  const y = date.getFullYear()
  const m = String(date.getMonth() + 1).padStart(2, '0')
  const d = String(date.getDate()).padStart(2, '0')
  return `${y}-${m}-${d}`
}

/** "2026-12-31" → a Date at local noon (noon keeps daylight-saving changes from shifting the day). */
export function fromIsoDate(iso: string): Date {
  const [y, m, d] = iso.split('-').map(Number)
  return new Date(y, m - 1, d, 12)
}

export function addDays(iso: string, days: number): string {
  const date = fromIsoDate(iso)
  date.setDate(date.getDate() + days)
  return toIsoDate(date)
}

/** Monday of the week the day is in. */
export function startOfWeek(iso: string): string {
  const day = fromIsoDate(iso).getDay() // 0 = Sunday
  return addDays(iso, -((day + 6) % 7))
}

export function weekDays(monday: string): string[] {
  return Array.from({ length: 7 }, (_, i) => addDays(monday, i))
}

export function todayIsoDate(): string {
  return toIsoDate(new Date())
}

/** "Mon 28" */
export function shortDayLabel(iso: string): string {
  const date = fromIsoDate(iso)
  return `${date.toLocaleDateString(undefined, { weekday: 'short' })} ${date.getDate()}`
}

/** "28 Dec – 3 Jan 2027" */
export function weekLabel(monday: string): string {
  const start = fromIsoDate(monday)
  const end = fromIsoDate(addDays(monday, 6))
  const startText = start.toLocaleDateString(undefined, { day: 'numeric', month: 'short' })
  const endText = end.toLocaleDateString(undefined, { day: 'numeric', month: 'short', year: 'numeric' })
  return `${startText} – ${endText}`
}

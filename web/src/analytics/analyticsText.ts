// Plain-language readings of the numbers, shown next to them.

/** Training Stress Balance (form): positive = fresh, very negative = overreaching. */
export function describeForm(tsb: number): { label: string; tone: 'success' | 'info' | 'warning' | 'error' } {
  if (tsb > 15) return { label: 'Very fresh (detraining risk if it lasts)', tone: 'info' }
  if (tsb > 5) return { label: 'Fresh: good for a race or key session', tone: 'success' }
  if (tsb >= -10) return { label: 'Neutral', tone: 'info' }
  if (tsb >= -30) return { label: 'Productive training load', tone: 'warning' }
  return { label: 'High fatigue: consider recovery', tone: 'error' }
}

/** Aerobic decoupling: below 5 % is the usual "aerobically fit" threshold. */
export function describeDecoupling(percent: number): string {
  if (percent < 5) return 'Steady: heart rate held up well'
  if (percent < 10) return 'Some drift in the second half'
  return 'Strong drift: pace not sustainable aerobically'
}

export const loadMethodLabel: Record<string, string> = {
  NormalizedTrimp: 'normalized TRIMP',
  HrTss: 'hrTSS (add resting/max HR for TRIMP)',
}

/** Full class names: Tailwind only generates classes it can see written out. */
export const toneTextClass = {
  success: 'text-success',
  info: 'text-info',
  warning: 'text-warning',
  error: 'text-error',
} as const

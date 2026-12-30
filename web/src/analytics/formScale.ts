// The form (TSB) scale shown on the dashboard gauge.

export const FORM_MIN = -40
export const FORM_MAX = 25

export interface FormBand {
  from: number
  to: number
  label: string
  colorClass: string
}

/** Same thresholds as describeForm(). */
export const formBands: FormBand[] = [
  { from: FORM_MIN, to: -30, label: 'High fatigue', colorClass: 'bg-error' },
  { from: -30, to: -10, label: 'Productive', colorClass: 'bg-warning' },
  { from: -10, to: 5, label: 'Neutral', colorClass: 'bg-info' },
  { from: 5, to: 15, label: 'Fresh', colorClass: 'bg-success' },
  { from: 15, to: FORM_MAX, label: 'Very fresh', colorClass: 'bg-secondary' },
]

/** 0–100 % position on the scale, clamped so extreme values sit at the ends. */
export function formPosition(tsb: number): number {
  const clamped = Math.min(FORM_MAX, Math.max(FORM_MIN, tsb))
  return ((clamped - FORM_MIN) / (FORM_MAX - FORM_MIN)) * 100
}

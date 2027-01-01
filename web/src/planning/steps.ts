import type { StepKind, StepTarget, TargetType, WorkoutStep } from './types'

// ---- Totals and text (mirror StepCalculator on the server) ----

function sum(steps: WorkoutStep[], value: (step: WorkoutStep) => number): number {
  return steps.reduce(
    (total, step) =>
      total + (step.kind === 'Repeat' ? Math.max(step.times ?? 0, 0) * sum(step.steps ?? [], value) : value(step)),
    0,
  )
}

export const totalSeconds = (steps: WorkoutStep[]) => sum(steps, (s) => s.duration?.seconds ?? 0)
export const totalMeters = (steps: WorkoutStep[]) => sum(steps, (s) => s.duration?.meters ?? 0)

export const kindLabel: Record<StepKind, string> = {
  WarmUp: 'Warm-up',
  Work: 'Work',
  Recovery: 'Recovery',
  Rest: 'Rest',
  CoolDown: 'Cool-down',
  Repeat: 'Repeat',
}

export const targetLabel: Record<TargetType, string> = {
  None: 'No target',
  HeartRateZone: 'HR zone',
  HeartRate: 'Heart rate (bpm)',
  Pace: 'Pace',
  Power: 'Power (W)',
  Rpe: 'RPE',
}

/** 270 → "4:30" */
export function formatPaceSeconds(seconds: number): string {
  const s = Math.round(seconds)
  return `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}`
}

/** "4:30" → 270, "270" → 270, anything else → NaN. */
export function parsePace(text: string): number {
  const trimmed = text.trim()
  const match = /^(\d{1,2}):([0-5]\d)$/.exec(trimmed)
  if (match) return Number(match[1]) * 60 + Number(match[2])
  return trimmed === '' ? NaN : Number(trimmed)
}

function durationText(step: WorkoutStep): string {
  const { seconds, meters } = step.duration ?? {}
  if (seconds != null) {
    if (seconds % 60 === 0) return `${seconds / 60} min`
    return seconds < 60 ? `${seconds} s` : `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, '0')} min`
  }
  if (meters != null) return meters >= 1000 && meters % 100 === 0 ? `${meters / 1000} km` : `${meters} m`
  return ''
}

export function describeTarget(target: StepTarget | null | undefined, sport: string): string {
  if (!target || target.type === 'None' || target.low == null) return ''
  const range = (format: (v: number) => string) =>
    target.high != null && target.high !== target.low ? `${format(target.low!)}–${format(target.high)}` : format(target.low!)
  switch (target.type) {
    case 'HeartRateZone':
      return target.high != null && target.high !== target.low ? `Z${target.low}–Z${target.high}` : `Z${target.low}`
    case 'HeartRate':
      return `${range(String)} bpm`
    case 'Pace':
      return `${range(formatPaceSeconds)} ${sport === 'Swimming' ? '/100 m' : '/km'}`
    case 'Power':
      return `${range(String)} W`
    case 'Rpe':
      return `RPE ${range(String)}`
    default:
      return ''
  }
}

/** One line per step, e.g. "Warm-up 15 min · Z1–Z2" or "6 × (Work 4 min · Z4, Recovery 2 min)". */
export function describeStep(step: WorkoutStep, workoutSport: string): string {
  const sport = step.sport ?? workoutSport
  if (step.kind === 'Repeat') {
    const inner = (step.steps ?? []).map((s) => describeStep(s, sport)).join(', ')
    return `${step.times ?? 0} × (${inner})`
  }
  const parts = [step.sport ? `${step.sport} ` : '', `${kindLabel[step.kind]} ${durationText(step)}`]
  const target = describeTarget(step.target, sport)
  return parts.join('') + (target ? ` · ${target}` : '')
}

// ---- Editor drafts: form-friendly strings, converted to and from API steps ----

export type DurationUnit = 'min' | 'sec' | 'km' | 'm'

export interface StepDraft {
  key: string
  kind: StepKind
  amount: string
  unit: DurationUnit
  targetType: TargetType
  low: string
  high: string
  times: string
  steps: StepDraft[]
  sport: string
}

let nextKey = 0
const newKey = () => `step-${++nextKey}`

export function emptyDraft(kind: StepKind = 'Work'): StepDraft {
  return {
    key: newKey(),
    kind,
    amount: kind === 'Repeat' ? '' : '10',
    unit: 'min',
    targetType: 'None',
    low: '',
    high: '',
    times: kind === 'Repeat' ? '4' : '',
    steps: kind === 'Repeat' ? [emptyDraft('Work'), emptyDraft('Recovery')] : [],
    sport: '',
  }
}

function targetValueText(type: TargetType, value: number | null | undefined): string {
  if (value == null) return ''
  return type === 'Pace' ? formatPaceSeconds(value) : String(value)
}

export function toDraft(step: WorkoutStep): StepDraft {
  const { seconds, meters } = step.duration ?? {}
  let amount = ''
  let unit: DurationUnit = 'min'
  if (seconds != null) {
    if (seconds % 60 === 0) amount = String(seconds / 60)
    else {
      amount = String(seconds)
      unit = 'sec'
    }
  } else if (meters != null) {
    if (meters >= 1000 && meters % 100 === 0) {
      amount = String(meters / 1000)
      unit = 'km'
    } else {
      amount = String(meters)
      unit = 'm'
    }
  }
  const targetType = step.target?.type ?? 'None'
  return {
    key: newKey(),
    kind: step.kind,
    amount,
    unit,
    targetType,
    low: targetValueText(targetType, step.target?.low),
    high: targetValueText(targetType, step.target?.high),
    times: step.times != null ? String(step.times) : '',
    steps: (step.steps ?? []).map(toDraft),
    sport: step.sport ?? '',
  }
}

const toNumber = (text: string) => (text.trim() === '' ? NaN : Number(text))

/**
 * Builds the API step. Invalid numbers become null so the server's validation reports them
 * with a clear message instead of the browser silently dropping the step.
 */
export function fromDraft(draft: StepDraft): WorkoutStep {
  const sport = draft.sport || null
  if (draft.kind === 'Repeat') {
    const times = toNumber(draft.times)
    return { kind: 'Repeat', times: Number.isFinite(times) ? times : null, steps: draft.steps.map(fromDraft), sport }
  }

  const amount = toNumber(draft.amount)
  const valid = Number.isFinite(amount) && amount > 0
  const duration = !valid
    ? null
    : draft.unit === 'min'
      ? { seconds: Math.round(amount * 60) }
      : draft.unit === 'sec'
        ? { seconds: Math.round(amount) }
        : draft.unit === 'km'
          ? { meters: Math.round(amount * 1000) }
          : { meters: Math.round(amount) }

  const parse = draft.targetType === 'Pace' ? parsePace : toNumber
  const low = parse(draft.low)
  const high = parse(draft.high)
  const target: StepTarget | null =
    draft.targetType === 'None'
      ? null
      : {
          type: draft.targetType,
          low: Number.isFinite(low) ? low : null,
          high: Number.isFinite(high) ? high : null,
        }

  return { kind: draft.kind, duration, target, sport }
}

// Mirrors the backend DTOs in TrainLab.Modules.Planning (Workouts/PlannedWorkoutDtos.cs, Steps/WorkoutStep.cs).

export const SPORTS = ['Running', 'Cycling', 'Swimming', 'Multisport', 'Training', 'Rest'] as const
export type PlannedSport = (typeof SPORTS)[number]

/** Sports a step can switch to inside a multisport (brick) workout. */
export const LEG_SPORTS = ['Running', 'Cycling', 'Swimming'] as const

export const INTENSITIES = ['Rest', 'Recovery', 'Easy', 'Endurance', 'Tempo', 'Threshold', 'VO2Max', 'Race'] as const
export type Intensity = (typeof INTENSITIES)[number]

export const STEP_KINDS = ['WarmUp', 'Work', 'Recovery', 'Rest', 'CoolDown', 'Repeat'] as const
export type StepKind = (typeof STEP_KINDS)[number]

export const TARGET_TYPES = ['None', 'HeartRateZone', 'HeartRate', 'Pace', 'Power', 'Rpe'] as const
export type TargetType = (typeof TARGET_TYPES)[number]

export interface StepDuration {
  seconds?: number | null
  meters?: number | null
}

export interface StepTarget {
  type: TargetType
  low?: number | null
  high?: number | null
}

export interface WorkoutStep {
  kind: StepKind
  duration?: StepDuration | null
  target?: StepTarget | null
  times?: number | null
  steps?: WorkoutStep[] | null
  sport?: string | null
  note?: string | null
}

/** Planned, Completed, Skipped, or Missed (planned, the day has passed, nothing done). */
export type WorkoutStatusName = 'Planned' | 'Completed' | 'Skipped' | 'Missed'

export interface PlannedWorkout {
  id: string
  date: string // yyyy-mm-dd, the athlete's local day
  sport: PlannedSport
  title: string
  description: string | null
  intensity: Intensity
  steps: WorkoutStep[]
  plannedSeconds: number | null
  plannedMeters: number | null
  status: WorkoutStatusName
  completedActivityId: string | null
  source: 'Manual' | 'Coach'
  updatedAt: string
}

export interface PlannedWorkoutRequest {
  date: string
  sport: PlannedSport
  title: string
  description: string | null
  intensity: Intensity
  steps: WorkoutStep[]
}

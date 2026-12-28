// Mirrors TrainLab.Modules.Analytics/Loads/AnalyticsDtos.cs.

export type LoadMethod = 'NormalizedTrimp' | 'HrTss'

export interface ZoneTime {
  zone: string
  seconds: number
}

export interface ActivityLoad {
  activityId: string
  load: number | null
  loadMethod: LoadMethod | null
  intensityFactor: number | null
  decouplingPercent: number | null
  timeInZones: ZoneTime[]
}

export interface PmcDay {
  date: string
  load: number
  ctl: number
  atl: number
  tsb: number
}

export interface Week {
  weekStart: string
  load: number
  movingSeconds: number
  activities: number
}

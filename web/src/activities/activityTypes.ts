// Mirrors the backend DTOs in TrainLab.Modules.Activities/Browsing/ActivityDtos.cs.

export interface ActivitySummary {
  id: string
  sport: string
  subSport: string | null
  startedAt: string
  elapsedSeconds: number
  timerSeconds: number
  distanceMeters: number | null
  averageHeartRate: number | null
  maxHeartRate: number | null
  averageSpeedMps: number | null
}

export interface ActivityPage {
  items: ActivitySummary[]
  page: number
  pageSize: number
  totalCount: number
}

export interface ActivityDetail {
  summary: ActivitySummary
  sampleCount: number
  hasHeartRate: boolean
  hasGps: boolean
  hasPower: boolean
}

export interface SamplePoint {
  offsetSeconds: number
  heartRate: number | null
  speedMps: number | null
  distanceMeters: number | null
  altitudeMeters: number | null
  power: number | null
  cadence: number | null
}

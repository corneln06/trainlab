import { describe, expect, it } from 'vitest'

import { addDays, startOfWeek, weekDays } from './dates'
import { describeStep, emptyDraft, fromDraft, parsePace, toDraft, totalMeters, totalSeconds } from './steps'
import type { WorkoutStep } from './types'

const intervals: WorkoutStep[] = [
  { kind: 'WarmUp', duration: { seconds: 900 }, target: { type: 'HeartRateZone', low: 1, high: 2 } },
  {
    kind: 'Repeat',
    times: 6,
    steps: [
      { kind: 'Work', duration: { seconds: 240 }, target: { type: 'HeartRateZone', low: 4, high: 4 } },
      { kind: 'Recovery', duration: { seconds: 120 } },
    ],
  },
  { kind: 'CoolDown', duration: { meters: 1000 } },
]

describe('steps', () => {
  it('counts repeats out like the server', () => {
    expect(totalSeconds(intervals)).toBe(900 + 6 * 360)
    expect(totalMeters(intervals)).toBe(1000)
  })

  it('describes steps in one line', () => {
    expect(describeStep(intervals[0], 'Running')).toBe('Warm-up 15 min · Z1–Z2')
    expect(describeStep(intervals[1], 'Running')).toBe('6 × (Work 4 min · Z4, Recovery 2 min)')
    expect(describeStep(intervals[2], 'Running')).toBe('Cool-down 1 km')
    expect(describeStep({ kind: 'Work', duration: { meters: 400 }, target: { type: 'Pace', low: 95 } }, 'Swimming')).toBe(
      'Work 400 m · 1:35 /100 m',
    )
  })

  it('round-trips through the editor draft', () => {
    const back = intervals.map(toDraft).map(fromDraft)
    expect(totalSeconds(back)).toBe(totalSeconds(intervals))
    expect(back[0].target).toEqual({ type: 'HeartRateZone', low: 1, high: 2 })
    expect(back[2].duration).toEqual({ meters: 1000 })
  })

  it('parses pace as m:ss or seconds', () => {
    expect(parsePace('4:30')).toBe(270)
    expect(parsePace('270')).toBe(270)
    expect(parsePace('4:75')).toBeNaN()
  })

  it('keeps invalid input visible to the server instead of dropping it', () => {
    const draft = { ...emptyDraft('Work'), amount: 'abc' }
    expect(fromDraft(draft).duration).toBeNull()
  })
})

describe('dates', () => {
  it('finds the Monday of a week', () => {
    expect(startOfWeek('2026-12-31')).toBe('2026-12-28') // Thursday → Monday
    expect(startOfWeek('2027-01-03')).toBe('2026-12-28') // Sunday → previous Monday
    expect(startOfWeek('2026-12-28')).toBe('2026-12-28')
  })

  it('crosses months and daylight-saving changes', () => {
    expect(addDays('2027-03-27', 2)).toBe('2027-03-29')
    expect(weekDays('2026-12-28')).toEqual([
      '2026-12-28', '2026-12-29', '2026-12-30', '2026-12-31', '2027-01-01', '2027-01-02', '2027-01-03',
    ])
  })
})

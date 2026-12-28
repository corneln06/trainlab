import { describe, expect, it } from 'vitest'
import { formatDistance, formatDuration, formatPace, formatSpeed, humanize, usesPace } from './format'

describe('formatDuration', () => {
  it.each([
    [0, '0:00'],
    [5, '0:05'],
    [305, '5:05'],
    [3725, '1:02:05'],
    [36000, '10:00:00'],
  ])('%s s → %s', (seconds, expected) => {
    expect(formatDuration(seconds)).toBe(expected)
  })
})

describe('formatDistance', () => {
  it.each<[number | null, string]>([
    [null, '–'],
    [850, '850 m'],
    [10250, '10.25 km'],
  ])('%s → %s', (meters, expected) => {
    expect(formatDistance(meters)).toBe(expected)
  })
})

describe('pace and speed', () => {
  it('turns 3.333 m/s into 5:00 /km', () => {
    expect(formatPace(1000 / 300)).toBe('5:00 /km')
  })

  it('shows a dash when not moving', () => {
    expect(formatPace(0)).toBe('–')
    expect(formatPace(null)).toBe('–')
  })

  it('turns m/s into km/h', () => {
    expect(formatSpeed(8.3333)).toBe('30.0 km/h')
  })

  it.each([
    ['Running', true],
    ['Swimming', true],
    ['Cycling', false],
  ])('%s uses pace: %s', (sport, expected) => {
    expect(usesPace(sport)).toBe(expected)
  })
})

describe('humanize', () => {
  it('splits PascalCase', () => {
    expect(humanize('IndoorCycling')).toBe('Indoor cycling')
    expect(humanize(null)).toBe('')
  })
})

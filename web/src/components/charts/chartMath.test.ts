import { describe, expect, it } from 'vitest'
import { extentOf, linePath, scale } from './chartMath'

describe('extentOf', () => {
  it('ignores nulls and pads the range', () => {
    const e = extentOf([null, 100, 200, undefined])!
    expect(e.min).toBeCloseTo(95)
    expect(e.max).toBeCloseTo(205)
  })

  it('returns null when there is no data', () => {
    expect(extentOf([null, null])).toBeNull()
  })

  it('widens a flat line', () => {
    const e = extentOf([150, 150])!
    expect(e.max).toBeGreaterThan(e.min)
  })
})

describe('linePath', () => {
  const x = { min: 0, max: 2 }
  const y = { min: 0, max: 10 }

  it('starts a new segment after a gap', () => {
    const path = linePath([0, 1, 2], [0, null, 10], x, y, 100, 50)
    expect(path).toBe('M0.0,50.0M100.0,0.0')
  })

  it('can invert the y axis (pace: faster is higher)', () => {
    expect(linePath([0], [10], x, y, 100, 50, true)).toBe('M0.0,50.0')
  })

  it('scales linearly', () => {
    expect(scale(5, y, 100)).toBe(50)
  })
})

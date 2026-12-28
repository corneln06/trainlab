import { describe, expect, it } from 'vitest'
import { boundsOf, intensity } from './heatmap'

describe('intensity', () => {
  it('runs from 0.2 for single points to 1 for the busiest cell', () => {
    expect(intensity(1, 100)).toBeCloseTo(0.2)
    expect(intensity(100, 100)).toBeCloseTo(1)
  })

  it('is full when every cell has one point', () => {
    expect(intensity(1, 1)).toBe(1)
  })
})

describe('boundsOf', () => {
  it('spans all cells', () => {
    expect(boundsOf([{ lat: 55, lon: 10, count: 1 }, { lat: 56, lon: 9, count: 3 }])).toEqual([[55, 9], [56, 10]])
    expect(boundsOf([])).toBeNull()
  })
})

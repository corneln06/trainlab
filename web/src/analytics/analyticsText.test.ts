import { describe, expect, it } from 'vitest'
import { describeDecoupling, describeForm } from './analyticsText'

describe('describeForm', () => {
  it.each([
    [20, 'info'],
    [10, 'success'],
    [0, 'info'],
    [-20, 'warning'],
    [-40, 'error'],
  ] as const)('TSB %s → %s', (tsb, tone) => {
    expect(describeForm(tsb).tone).toBe(tone)
  })
})

describe('describeDecoupling', () => {
  it('treats under 5 % as steady', () => {
    expect(describeDecoupling(3)).toMatch(/Steady/)
    expect(describeDecoupling(12)).toMatch(/Strong/)
  })
})

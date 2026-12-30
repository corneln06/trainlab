import { describe, expect, it } from 'vitest'
import { FORM_MAX, FORM_MIN, formBands, formPosition } from './formScale'

describe('formPosition', () => {
  it('maps the ends of the scale to 0 and 100 %', () => {
    expect(formPosition(FORM_MIN)).toBe(0)
    expect(formPosition(FORM_MAX)).toBe(100)
  })

  it('clamps values outside the scale', () => {
    expect(formPosition(-90)).toBe(0)
    expect(formPosition(60)).toBe(100)
  })

  it('bands cover the scale without gaps', () => {
    for (let i = 1; i < formBands.length; i++) {
      expect(formBands[i].from).toBe(formBands[i - 1].to)
    }
    expect(formBands[0].from).toBe(FORM_MIN)
    expect(formBands.at(-1)!.to).toBe(FORM_MAX)
  })
})

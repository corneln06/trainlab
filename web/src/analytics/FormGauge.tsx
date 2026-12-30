import { FORM_MAX, FORM_MIN, formBands, formPosition } from './formScale'

/**
 * Today's form (TSB) on a horizon line: where you stand between "too tired"
 * and "too rested". The dashboard's one bold element.
 */
export function FormGauge({ tsb }: { tsb: number }) {
  const position = formPosition(tsb)
  const span = FORM_MAX - FORM_MIN

  return (
    <div className="w-full">
      <div className="relative h-2 w-full">
        <div className="absolute inset-0 flex gap-0.5 overflow-hidden rounded-full">
          {formBands.map((band) => (
            <div
              key={band.label}
              className={`${band.colorClass} opacity-35`}
              style={{ width: `${((band.to - band.from) / span) * 100}%` }}
            />
          ))}
        </div>
        <div
          className="absolute top-1/2 h-5 w-5 -translate-x-1/2 -translate-y-1/2 rounded-full border-2 border-base-content bg-base-100 shadow-[0_0_14px] shadow-primary/60 transition-[left] duration-700 motion-reduce:transition-none"
          style={{ left: `${position}%` }}
          role="img"
          aria-label={`Form ${Math.round(tsb)}`}
        />
      </div>
      <div className="mt-2 flex text-[11px] opacity-60">
        {formBands.map((band) => (
          <span key={band.label} className="truncate text-center" style={{ width: `${((band.to - band.from) / span) * 100}%` }}>
            {band.label}
          </span>
        ))}
      </div>
    </div>
  )
}

import { LEG_SPORTS, STEP_KINDS, TARGET_TYPES, type StepKind, type TargetType } from './types'
import { emptyDraft, kindLabel, targetLabel, type DurationUnit, type StepDraft } from './steps'

interface Props {
  steps: StepDraft[]
  onChange: (steps: StepDraft[]) => void
  /** Multisport workouts let each step pick its own sport. */
  multisport: boolean
  /** Inside a repeat: no nested repeats. */
  nested?: boolean
}

/** Edits a list of structured steps. Repeats contain their own (flat) list. */
export default function StepsEditor({ steps, onChange, multisport, nested = false }: Props) {
  const update = (index: number, changes: Partial<StepDraft>) =>
    onChange(steps.map((s, i) => (i === index ? { ...s, ...changes } : s)))
  const remove = (index: number) => onChange(steps.filter((_, i) => i !== index))
  const move = (index: number, by: number) => {
    const target = index + by
    if (target < 0 || target >= steps.length) return
    const copy = [...steps]
    ;[copy[index], copy[target]] = [copy[target], copy[index]]
    onChange(copy)
  }
  const kinds = nested ? STEP_KINDS.filter((k) => k !== 'Repeat') : STEP_KINDS

  return (
    <div className="flex flex-col gap-2">
      {steps.map((step, index) => (
        <div key={step.key} className={`rounded-box border border-base-300 p-3 ${nested ? 'bg-base-200/40' : ''}`}>
          <div className="flex flex-wrap items-end gap-2">
            <label className="flex flex-col gap-1">
              <span className="text-xs opacity-70">Step</span>
              <select
                className="select select-sm"
                value={step.kind}
                onChange={(e) => {
                  const kind = e.target.value as StepKind
                  // Switching to or from a repeat changes the shape, so start that part fresh.
                  update(index, kind === 'Repeat' || step.kind === 'Repeat' ? { ...emptyDraft(kind), key: step.key } : { kind })
                }}
              >
                {kinds.map((k) => (
                  <option key={k} value={k}>{kindLabel[k]}</option>
                ))}
              </select>
            </label>

            {multisport && !nested && (
              <label className="flex flex-col gap-1">
                <span className="text-xs opacity-70">Sport</span>
                <select className="select select-sm" value={step.sport} onChange={(e) => update(index, { sport: e.target.value })}>
                  <option value="">(transition / none)</option>
                  {LEG_SPORTS.map((s) => (
                    <option key={s} value={s}>{s}</option>
                  ))}
                </select>
              </label>
            )}

            {step.kind === 'Repeat' ? (
              <label className="flex flex-col gap-1">
                <span className="text-xs opacity-70">Times</span>
                <input
                  type="number"
                  min={1}
                  max={50}
                  className="input input-sm w-20"
                  value={step.times}
                  onChange={(e) => update(index, { times: e.target.value })}
                />
              </label>
            ) : (
              <>
                <label className="flex flex-col gap-1">
                  <span className="text-xs opacity-70">Length</span>
                  <div className="join">
                    <input
                      type="number"
                      min={0}
                      step="any"
                      className="input input-sm join-item w-20"
                      value={step.amount}
                      onChange={(e) => update(index, { amount: e.target.value })}
                    />
                    <select
                      className="select select-sm join-item"
                      value={step.unit}
                      onChange={(e) => update(index, { unit: e.target.value as DurationUnit })}
                    >
                      <option value="min">min</option>
                      <option value="sec">sec</option>
                      <option value="km">km</option>
                      <option value="m">m</option>
                    </select>
                  </div>
                </label>

                <label className="flex flex-col gap-1">
                  <span className="text-xs opacity-70">Target</span>
                  <select
                    className="select select-sm"
                    value={step.targetType}
                    onChange={(e) => update(index, { targetType: e.target.value as TargetType, low: '', high: '' })}
                  >
                    {TARGET_TYPES.map((t) => (
                      <option key={t} value={t}>{targetLabel[t]}</option>
                    ))}
                  </select>
                </label>

                {step.targetType !== 'None' && (
                  <label className="flex flex-col gap-1">
                    <span className="text-xs opacity-70">
                      {step.targetType === 'Pace' ? 'From – to (m:ss)' : 'From – to'}
                    </span>
                    <div className="join">
                      <input
                        className="input input-sm join-item w-20"
                        value={step.low}
                        placeholder={step.targetType === 'Pace' ? '4:30' : ''}
                        onChange={(e) => update(index, { low: e.target.value })}
                      />
                      <input
                        className="input input-sm join-item w-20"
                        value={step.high}
                        placeholder="optional"
                        onChange={(e) => update(index, { high: e.target.value })}
                      />
                    </div>
                  </label>
                )}
              </>
            )}

            <div className="ml-auto flex gap-1">
              <button type="button" className="btn btn-ghost btn-xs" onClick={() => move(index, -1)} disabled={index === 0} aria-label="Move up">↑</button>
              <button type="button" className="btn btn-ghost btn-xs" onClick={() => move(index, 1)} disabled={index === steps.length - 1} aria-label="Move down">↓</button>
              <button type="button" className="btn btn-ghost btn-xs text-error" onClick={() => remove(index)} aria-label="Remove step">✕</button>
            </div>
          </div>

          {step.kind === 'Repeat' && (
            <div className="mt-3 border-l-2 border-primary/40 pl-3">
              <StepsEditor
                steps={step.steps}
                onChange={(children) => update(index, { steps: children })}
                multisport={multisport}
                nested
              />
            </div>
          )}
        </div>
      ))}

      <div className="flex flex-wrap gap-2">
        {(nested ? (['Work', 'Recovery'] as const) : (['WarmUp', 'Work', 'Recovery', 'CoolDown', 'Repeat'] as const)).map((kind) => (
          <button key={kind} type="button" className="btn btn-ghost btn-xs" onClick={() => onChange([...steps, emptyDraft(kind)])}>
            + {kindLabel[kind]}
          </button>
        ))}
      </div>
    </div>
  )
}

import { useEffect, useRef, useState, type FormEvent } from 'react'
import { Link } from 'react-router'

import { formatDistance, formatDuration } from '../lib/format'
import { ValidationError } from '../profile/useProfile'
import { fromDraft, toDraft, totalMeters, totalSeconds, type StepDraft } from './steps'
import StepsEditor from './StepsEditor'
import { INTENSITIES, SPORTS, type Intensity, type PlannedSport, type PlannedWorkout } from './types'
import { useDeleteWorkout, useSaveWorkout, useSetWorkoutStatus } from './usePlanning'

interface Props {
  /** The workout to edit, or null to create one on defaultDate. */
  workout: PlannedWorkout | null
  defaultDate: string
  onClose: () => void
}

export default function WorkoutDialog({ workout, defaultDate, onClose }: Props) {
  const dialog = useRef<HTMLDialogElement>(null)
  const [date, setDate] = useState(workout?.date ?? defaultDate)
  const [sport, setSport] = useState<PlannedSport>(workout?.sport ?? 'Running')
  const [intensity, setIntensity] = useState<Intensity>(workout?.intensity ?? 'Easy')
  const [title, setTitle] = useState(workout?.title ?? '')
  const [description, setDescription] = useState(workout?.description ?? '')
  const [steps, setSteps] = useState<StepDraft[]>(() => (workout?.steps ?? []).map(toDraft))

  const save = useSaveWorkout()
  const remove = useDeleteWorkout()
  const setStatus = useSetWorkoutStatus()

  useEffect(() => {
    dialog.current?.showModal()
  }, [])

  const isRest = sport === 'Rest'
  const apiSteps = isRest ? [] : steps.map(fromDraft)
  const seconds = totalSeconds(apiSteps)
  const meters = totalMeters(apiSteps)
  const errors = save.error instanceof ValidationError ? Object.values(save.error.errors).flat() : []

  function changeSport(next: PlannedSport) {
    setSport(next)
    // Rest days and intensity Rest go together (the server checks this too).
    if (next === 'Rest') setIntensity('Rest')
    else if (intensity === 'Rest') setIntensity('Easy')
  }

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    save.mutate(
      {
        id: workout?.id,
        request: {
          date,
          sport,
          intensity,
          title: title.trim() || (isRest ? 'Rest day' : `${intensity} ${sport.toLowerCase()}`),
          description: description.trim() || null,
          steps: apiSteps,
        },
      },
      { onSuccess: onClose },
    )
  }

  const canSkip = workout && (workout.status === 'Planned' || workout.status === 'Missed')

  return (
    <dialog ref={dialog} className="modal" onClose={onClose}>
      <form onSubmit={handleSubmit} className="modal-box panel max-w-3xl">
        <h2 className="text-lg font-semibold">{workout ? 'Edit workout' : 'Plan a workout'}</h2>

        {workout?.status === 'Completed' && workout.completedActivityId && (
          <p className="mt-1 text-sm text-success">
            Done — <Link className="link" to={`/activities/${workout.completedActivityId}`}>see the activity</Link>
          </p>
        )}

        <div className="mt-4 grid gap-3 sm:grid-cols-3">
          <label className="flex flex-col gap-1">
            <span className="text-sm">Day</span>
            <input type="date" className="input w-full" value={date} onChange={(e) => setDate(e.target.value)} required />
          </label>
          <label className="flex flex-col gap-1">
            <span className="text-sm">Sport</span>
            <select className="select w-full" value={sport} onChange={(e) => changeSport(e.target.value as PlannedSport)}>
              {SPORTS.map((s) => (
                <option key={s} value={s}>{s === 'Multisport' ? 'Multisport (brick)' : s === 'Training' ? 'Strength / other' : s}</option>
              ))}
            </select>
          </label>
          <label className="flex flex-col gap-1">
            <span className="text-sm">Intensity</span>
            <select
              className="select w-full"
              value={intensity}
              onChange={(e) => setIntensity(e.target.value as Intensity)}
              disabled={isRest}
            >
              {INTENSITIES.filter((i) => isRest || i !== 'Rest').map((i) => (
                <option key={i} value={i}>{i === 'VO2Max' ? 'VO2max' : i}</option>
              ))}
            </select>
          </label>
        </div>

        <label className="mt-3 flex flex-col gap-1">
          <span className="text-sm">Title</span>
          <input
            className="input w-full"
            value={title}
            maxLength={120}
            placeholder={isRest ? 'Rest day' : 'e.g. 6 × 4 min threshold'}
            onChange={(e) => setTitle(e.target.value)}
          />
        </label>

        <label className="mt-3 flex flex-col gap-1">
          <span className="text-sm">Notes</span>
          <textarea
            className="textarea w-full"
            rows={2}
            maxLength={2000}
            value={description}
            onChange={(e) => setDescription(e.target.value)}
          />
        </label>

        {!isRest && (
          <div className="mt-4">
            <div className="mb-2 flex items-baseline justify-between">
              <span className="text-sm font-medium">Steps</span>
              <span className="text-xs opacity-70 tabular-nums">
                {seconds > 0 && formatDuration(seconds)}
                {seconds > 0 && meters > 0 && ' + '}
                {meters > 0 && formatDistance(meters)}
              </span>
            </div>
            <StepsEditor steps={steps} onChange={setSteps} multisport={sport === 'Multisport'} />
          </div>
        )}

        {errors.length > 0 && (
          <div role="alert" className="alert alert-error mt-4 text-sm">
            <ul className="list-disc pl-4">{errors.map((e) => <li key={e}>{e}</li>)}</ul>
          </div>
        )}
        {save.isError && errors.length === 0 && <div role="alert" className="alert alert-error mt-4">{save.error.message}</div>}

        <div className="modal-action flex-wrap">
          {workout && (
            <button
              type="button"
              className="btn btn-ghost text-error mr-auto"
              disabled={remove.isPending}
              onClick={() => {
                if (window.confirm('Delete this planned workout?')) remove.mutate(workout.id, { onSuccess: onClose })
              }}
            >
              Delete
            </button>
          )}
          {canSkip && (
            <button type="button" className="btn btn-ghost" onClick={() => setStatus.mutate({ id: workout.id, status: 'Skipped' }, { onSuccess: onClose })}>
              Mark skipped
            </button>
          )}
          {workout?.status === 'Skipped' && (
            <button type="button" className="btn btn-ghost" onClick={() => setStatus.mutate({ id: workout.id, status: 'Planned' }, { onSuccess: onClose })}>
              Undo skip
            </button>
          )}
          <button type="button" className="btn btn-ghost" onClick={onClose}>Cancel</button>
          <button type="submit" className="btn btn-primary" disabled={save.isPending}>
            {save.isPending && <span className="loading loading-spinner loading-xs" />}
            Save
          </button>
        </div>
      </form>
      <form method="dialog" className="modal-backdrop">
        <button aria-label="Close">close</button>
      </form>
    </dialog>
  )
}

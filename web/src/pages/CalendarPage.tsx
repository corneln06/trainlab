import { useState } from 'react'
import { Link } from 'react-router'

import { formatDistance, formatDuration } from '../lib/format'
import { addDays, shortDayLabel, startOfWeek, todayIsoDate, toIsoDate, weekDays, weekLabel } from '../planning/dates'
import { describeStep } from '../planning/steps'
import type { Intensity, PlannedWorkout, WorkoutStatusName } from '../planning/types'
import { useActivitiesBetween, usePlannedWorkouts } from '../planning/usePlanning'
import WorkoutDialog from '../planning/WorkoutDialog'

// Full class names (Tailwind only ships classes it can see in the source).
const intensityBar: Record<Intensity, string> = {
  Rest: 'bg-base-content/20',
  Recovery: 'bg-success/60',
  Easy: 'bg-success',
  Endurance: 'bg-info',
  Tempo: 'bg-warning/80',
  Threshold: 'bg-warning',
  VO2Max: 'bg-error',
  Race: 'bg-secondary',
}

const statusBadge: Record<WorkoutStatusName, string> = {
  Planned: '',
  Completed: 'badge-success',
  Skipped: 'badge-ghost',
  Missed: 'badge-error badge-outline',
}

type Editing = { workout: PlannedWorkout | null; date: string } | null

export default function CalendarPage() {
  const today = todayIsoDate()
  const [monday, setMonday] = useState(() => startOfWeek(today))
  const [editing, setEditing] = useState<Editing>(null)
  const days = weekDays(monday)
  const sunday = days[6]

  const workouts = usePlannedWorkouts(monday, sunday)
  const activities = useActivitiesBetween(monday, sunday)

  // Activities that didn't complete a planned workout still show up, so the week is complete.
  const linked = new Set((workouts.data ?? []).map((w) => w.completedActivityId).filter(Boolean))
  const unplanned = (activities.data?.items ?? []).filter((a) => !linked.has(a.id))

  const weekSeconds = (workouts.data ?? []).reduce((sum, w) => sum + (w.plannedSeconds ?? 0), 0)

  return (
    <div className="mx-auto flex max-w-7xl flex-col gap-6">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold">Calendar</h1>
          <p className="mt-1 opacity-70">
            {weekLabel(monday)}
            {weekSeconds > 0 && <span className="tabular-nums"> · {formatDuration(weekSeconds)} planned</span>}
          </p>
        </div>
        <div className="join">
          <button className="btn btn-sm join-item" onClick={() => setMonday(addDays(monday, -7))} aria-label="Previous week">←</button>
          <button className="btn btn-sm join-item" onClick={() => setMonday(startOfWeek(today))}>This week</button>
          <button className="btn btn-sm join-item" onClick={() => setMonday(addDays(monday, 7))} aria-label="Next week">→</button>
        </div>
      </div>

      {(workouts.isError || activities.isError) && (
        <div role="alert" className="alert alert-error">Could not load the calendar.</div>
      )}

      <div className="grid gap-3 md:grid-cols-7">
        {days.map((day) => {
          const dayWorkouts = (workouts.data ?? []).filter((w) => w.date === day)
          const dayActivities = unplanned.filter((a) => toIsoDate(new Date(a.startedAt)) === day)
          return (
            <section
              key={day}
              className={`panel flex min-h-40 flex-col gap-2 rounded-box p-2 ${day === today ? 'ring-1 ring-primary/60' : ''}`}
            >
              <header className="flex items-center justify-between px-1">
                <span className={`text-sm ${day === today ? 'font-semibold text-primary' : 'opacity-70'}`}>
                  {shortDayLabel(day)}
                </span>
                <button
                  className="btn btn-ghost btn-xs"
                  onClick={() => setEditing({ workout: null, date: day })}
                  aria-label={`Plan a workout on ${day}`}
                >
                  +
                </button>
              </header>

              {dayWorkouts.map((w) => (
                <button
                  key={w.id}
                  className="flex overflow-hidden rounded-field bg-base-200/60 text-left transition hover:bg-base-200"
                  onClick={() => setEditing({ workout: w, date: day })}
                >
                  <span className={`w-1 shrink-0 ${intensityBar[w.intensity]}`} />
                  <span className="flex min-w-0 flex-col gap-0.5 p-2">
                    <span className="truncate text-sm font-medium">{w.title}</span>
                    <span className="text-xs opacity-70 tabular-nums">
                      {w.sport !== 'Rest' && w.sport}
                      {w.plannedSeconds ? ` · ${formatDuration(w.plannedSeconds)}` : ''}
                      {w.plannedMeters ? ` · ${formatDistance(w.plannedMeters)}` : ''}
                    </span>
                    {w.steps.length > 0 && (
                      <span className="line-clamp-2 text-xs opacity-60">{w.steps.map((s) => describeStep(s, w.sport)).join(' → ')}</span>
                    )}
                    {w.status !== 'Planned' && <span className={`badge badge-xs mt-1 ${statusBadge[w.status]}`}>{w.status}</span>}
                  </span>
                </button>
              ))}

              {dayActivities.map((a) => (
                <Link
                  key={a.id}
                  to={`/activities/${a.id}`}
                  className="rounded-field border border-dashed border-base-300 p-2 text-xs opacity-80 hover:opacity-100"
                >
                  <span className="font-medium">{a.sport}</span> · {formatDuration(a.timerSeconds)}
                  <span className="block opacity-70">not planned</span>
                </Link>
              ))}

              {(workouts.isPending || activities.isPending) && <span className="loading loading-dots loading-xs mx-auto opacity-50" />}
            </section>
          )
        })}
      </div>

      <p className="text-xs opacity-60">
        A finished activity ticks off the planned workout of that day with the same sport (any sport for a multisport plan).
        Planned workouts in the past that weren't done show as missed.
      </p>

      {editing && (
        <WorkoutDialog
          key={editing.workout?.id ?? `new-${editing.date}`}
          workout={editing.workout}
          defaultDate={editing.date}
          onClose={() => setEditing(null)}
        />
      )}
    </div>
  )
}

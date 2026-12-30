import { useState } from 'react'
import { describeForm, toneTextClass } from '../analytics/analyticsText'
import { usePmc, useRecalculate, useWeekly } from '../analytics/useAnalytics'
import { BarChart } from '../components/charts/BarChart'
import { MultiLineChart } from '../components/charts/MultiLineChart'
import { formatDuration } from '../lib/format'

const ranges = [42, 90, 180, 365]

function shortDate(ms: number) {
  return new Date(ms).toLocaleDateString(undefined, { day: 'numeric', month: 'short' })
}

export default function AnalyticsPage() {
  const [days, setDays] = useState(90)
  const pmc = usePmc(days)
  const weekly = useWeekly(12)
  const recalculate = useRecalculate()

  const today = pmc.data?.at(-1)
  const form = today ? describeForm(today.tsb) : null
  const xs = (pmc.data ?? []).map((d) => Date.parse(d.date))

  return (
    <div className="mx-auto flex max-w-5xl flex-col gap-6">
      <div>
        <h1 className="text-2xl font-bold">Analytics</h1>
        <p className="mt-1 opacity-70">
          Fitness (CTL, 42-day average load), fatigue (ATL, 7-day) and form (TSB = yesterday's fitness − fatigue).
        </p>
      </div>

      {today && (
        <div className="stats stats-vertical panel sm:stats-horizontal">
          <div className="stat">
            <div className="stat-title">Fitness (CTL)</div>
            <div className="stat-value text-info">{Math.round(today.ctl)}</div>
          </div>
          <div className="stat">
            <div className="stat-title">Fatigue (ATL)</div>
            <div className="stat-value text-error">{Math.round(today.atl)}</div>
          </div>
          <div className="stat">
            <div className="stat-title">Form (TSB)</div>
            <div className="stat-value">{Math.round(today.tsb)}</div>
            {form && <div className={`stat-desc ${toneTextClass[form.tone]}`}>{form.label}</div>}
          </div>
        </div>
      )}

      <div className="card panel">
        <div className="card-body">
          <div role="tablist" className="tabs tabs-box self-end">
            {ranges.map((r) => (
              <button key={r} role="tab" className={`tab ${days === r ? 'tab-active' : ''}`} onClick={() => setDays(r)}>
                {r} d
              </button>
            ))}
          </div>
          {pmc.isPending && <span className="loading loading-spinner" />}
          {pmc.isError && <div role="alert" className="alert alert-error">Could not load the chart.</div>}
          {pmc.data && pmc.data.every((d) => d.ctl === 0 && d.load === 0) ? (
            <p className="opacity-70">
              No training load yet. Set your threshold heart rate on the Zones page, then import activities.
            </p>
          ) : (
            pmc.data && (
              <MultiLineChart
                title="Performance management"
                xs={xs}
                zeroLine
                formatX={shortDate}
                series={[
                  { label: 'Fitness', ys: pmc.data.map((d) => d.ctl), colorClass: 'text-info' },
                  { label: 'Fatigue', ys: pmc.data.map((d) => d.atl), colorClass: 'text-error' },
                  { label: 'Form', ys: pmc.data.map((d) => d.tsb), colorClass: 'text-warning' },
                ]}
              />
            )
          )}
        </div>
      </div>

      {weekly.data && (
        <div className="card panel">
          <div className="card-body">
            <BarChart
              title="Weekly training load"
              bars={weekly.data.map((w) => ({
                label: shortDate(Date.parse(w.weekStart)),
                value: w.load,
                title: `${w.activities} activities, ${formatDuration(w.movingSeconds)}`,
              }))}
            />
          </div>
        </div>
      )}

      <div className="flex flex-wrap items-center justify-between gap-4">
        <p className="max-w-2xl text-xs opacity-60">
          Load per activity is normalized TRIMP: Banister's heart-rate-reserve formula, scaled so one hour at your
          threshold heart rate = 100. Days follow the time zone in your settings. Changing zones or heart rates
          recalculates your history automatically.
        </p>
        <button className="btn btn-ghost btn-sm" onClick={() => recalculate.mutate()} disabled={recalculate.isPending}>
          {recalculate.isPending && <span className="loading loading-spinner loading-xs" />}
          {recalculate.isPending ? 'Recalculating' : 'Recalculate all activities'}
        </button>
      </div>
      {recalculate.isError && <div role="alert" className="alert alert-error">{recalculate.error.message}</div>}
    </div>
  )
}

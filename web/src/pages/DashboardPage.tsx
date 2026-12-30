import { Link } from 'react-router'
import { useActivityPage } from '../activities/useActivities'
import { describeForm, toneTextClass } from '../analytics/analyticsText'
import { FormGauge } from '../analytics/FormGauge'
import { usePmc, useWeekly } from '../analytics/useAnalytics'
import { MultiLineChart } from '../components/charts/MultiLineChart'
import { formatDateTime, formatDistance, formatDuration } from '../lib/format'

function greeting(date = new Date()) {
  const h = date.getHours()
  return h < 5 ? 'Late night' : h < 12 ? 'Good morning' : h < 18 ? 'Good afternoon' : 'Good evening'
}

export default function DashboardPage() {
  const pmc = usePmc(42)
  const weekly = useWeekly(1)
  const recent = useActivityPage(1, null)

  const today = pmc.data?.at(-1)
  const thisWeek = weekly.data?.at(-1)
  const form = today ? describeForm(today.tsb) : null
  const hasLoad = pmc.data?.some((d) => d.ctl > 0) ?? false

  return (
    <div className="mx-auto flex max-w-5xl flex-col gap-6">
      <section className="panel relative overflow-hidden p-6 sm:p-8">
        <div className="pointer-events-none absolute -right-24 -top-24 h-64 w-64 rounded-full bg-primary/10 blur-3xl" />
        <p className="text-sm opacity-60">{greeting()}</p>

        {today && hasLoad ? (
          <div className="mt-4 grid gap-8 md:grid-cols-[1fr_auto] md:items-end">
            <div className="flex flex-col gap-5">
              <div className="flex items-baseline gap-4">
                <span className="text-6xl font-semibold tracking-tight tabular">
                  {today.tsb > 0 ? '+' : ''}
                  {Math.round(today.tsb)}
                </span>
                <div>
                  <p className="text-sm opacity-60">Form today</p>
                  {form && <p className={`font-medium ${toneTextClass[form.tone]}`}>{form.label}</p>}
                </div>
              </div>
              <FormGauge tsb={today.tsb} />
            </div>

            <dl className="grid grid-cols-3 gap-6 md:gap-8">
              <div>
                <dt className="text-xs opacity-60">Fitness</dt>
                <dd className="text-2xl font-semibold text-info tabular">{Math.round(today.ctl)}</dd>
              </div>
              <div>
                <dt className="text-xs opacity-60">Fatigue</dt>
                <dd className="text-2xl font-semibold text-error tabular">{Math.round(today.atl)}</dd>
              </div>
              <div>
                <dt className="text-xs opacity-60">This week</dt>
                <dd className="text-2xl font-semibold tabular">{thisWeek ? formatDuration(thisWeek.movingSeconds) : '–'}</dd>
              </div>
            </dl>
          </div>
        ) : (
          <div className="mt-4 max-w-xl">
            <h1 className="text-3xl font-semibold">Your training, measured</h1>
            <p className="mt-2 opacity-70">
              Set your threshold heart rate, then import your .fit files. Your fitness, fatigue and form appear here.
            </p>
            <div className="mt-5 flex flex-wrap gap-2">
              <Link to="/zones" className="btn btn-primary btn-sm">Set zones</Link>
              <Link to="/import" className="btn btn-ghost btn-sm">Import files</Link>
            </div>
          </div>
        )}
      </section>

      {hasLoad && pmc.data && (
        <section className="panel p-6">
          <MultiLineChart
            title="Last 6 weeks"
            height={210}
            xs={pmc.data.map((d) => Date.parse(d.date))}
            zeroLine
            formatX={(ms) => new Date(ms).toLocaleDateString(undefined, { day: 'numeric', month: 'short' })}
            series={[
              { label: 'Fitness', ys: pmc.data.map((d) => d.ctl), colorClass: 'text-info' },
              { label: 'Fatigue', ys: pmc.data.map((d) => d.atl), colorClass: 'text-error' },
              { label: 'Form', ys: pmc.data.map((d) => d.tsb), colorClass: 'text-warning' },
            ]}
          />
        </section>
      )}

      <section className="panel p-6">
        <div className="mb-2 flex items-center justify-between">
          <h2 className="font-semibold">Recent activities</h2>
          <Link to="/activities" className="link link-hover text-sm opacity-70">See all</Link>
        </div>
        {recent.data && recent.data.items.length === 0 && (
          <p className="opacity-70">
            Nothing here yet. <Link to="/import" className="link">Import your first .fit files</Link>.
          </p>
        )}
        <ul className="divide-y divide-base-300">
          {recent.data?.items.slice(0, 5).map((a) => (
            <li key={a.id}>
              <Link to={`/activities/${a.id}`} className="flex items-center justify-between gap-4 rounded-lg px-2 py-3 hover:bg-base-200">
                <span className="flex flex-col">
                  <span className="font-medium">{a.sport}</span>
                  <span className="text-xs opacity-60">{formatDateTime(a.startedAt)}</span>
                </span>
                <span className="text-right text-sm tabular">
                  <span className="block">{formatDistance(a.distanceMeters)}</span>
                  <span className="block text-xs opacity-60">{formatDuration(a.timerSeconds)}</span>
                </span>
              </Link>
            </li>
          ))}
        </ul>
      </section>
    </div>
  )
}

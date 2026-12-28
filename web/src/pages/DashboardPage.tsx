import { Link } from 'react-router'
import { useActivityPage } from '../activities/useActivities'
import { describeForm, toneTextClass } from '../analytics/analyticsText'
import { usePmc, useWeekly } from '../analytics/useAnalytics'
import { MultiLineChart } from '../components/charts/MultiLineChart'
import { formatDateTime, formatDistance, formatDuration } from '../lib/format'

export default function DashboardPage() {
  const pmc = usePmc(42)
  const weekly = useWeekly(1)
  const recent = useActivityPage(1, null)

  const today = pmc.data?.at(-1)
  const thisWeek = weekly.data?.at(-1)
  const form = today ? describeForm(today.tsb) : null

  return (
    <div className="flex max-w-5xl flex-col gap-6">
      <h1 className="text-2xl font-bold">Dashboard</h1>

      <div className="stats stats-vertical bg-base-100 shadow md:stats-horizontal">
        <div className="stat">
          <div className="stat-title">Fitness</div>
          <div className="stat-value text-info">{today ? Math.round(today.ctl) : '–'}</div>
        </div>
        <div className="stat">
          <div className="stat-title">Form</div>
          <div className="stat-value">{today ? Math.round(today.tsb) : '–'}</div>
          {form && <div className={`stat-desc ${toneTextClass[form.tone]}`}>{form.label}</div>}
        </div>
        <div className="stat">
          <div className="stat-title">This week</div>
          <div className="stat-value">{thisWeek ? formatDuration(thisWeek.movingSeconds) : '–'}</div>
          {thisWeek && <div className="stat-desc">{thisWeek.activities} activities · load {Math.round(thisWeek.load)}</div>}
        </div>
      </div>

      {pmc.data && pmc.data.some((d) => d.ctl > 0) && (
        <div className="card bg-base-100 shadow">
          <div className="card-body">
            <MultiLineChart
              title="Last 6 weeks"
              height={200}
              xs={pmc.data.map((d) => Date.parse(d.date))}
              zeroLine
              formatX={(ms) => new Date(ms).toLocaleDateString(undefined, { day: 'numeric', month: 'short' })}
              series={[
                { label: 'Fitness', ys: pmc.data.map((d) => d.ctl), colorClass: 'text-info' },
                { label: 'Fatigue', ys: pmc.data.map((d) => d.atl), colorClass: 'text-error' },
                { label: 'Form', ys: pmc.data.map((d) => d.tsb), colorClass: 'text-warning' },
              ]}
            />
          </div>
        </div>
      )}

      <div className="card bg-base-100 shadow">
        <div className="card-body">
          <div className="flex items-center justify-between">
            <h2 className="card-title text-base">Recent activities</h2>
            <Link to="/activities" className="link link-hover text-sm">All activities →</Link>
          </div>
          {recent.data && recent.data.items.length === 0 && (
            <p className="opacity-70">
              Nothing here yet. <Link to="/import" className="link">Import your first .fit files</Link>.
            </p>
          )}
          <ul className="divide-y divide-base-300">
            {recent.data?.items.slice(0, 5).map((a) => (
              <li key={a.id}>
                <Link to={`/activities/${a.id}`} className="flex justify-between gap-4 py-2 hover:opacity-80">
                  <span>
                    <span className="font-medium">{a.sport}</span>
                    <span className="ml-2 text-sm opacity-60">{formatDateTime(a.startedAt)}</span>
                  </span>
                  <span className="text-sm opacity-80">
                    {formatDistance(a.distanceMeters)} · {formatDuration(a.timerSeconds)}
                  </span>
                </Link>
              </li>
            ))}
          </ul>
        </div>
      </div>
    </div>
  )
}

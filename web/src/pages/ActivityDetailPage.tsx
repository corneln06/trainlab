import { Link, useParams } from 'react-router'
import { useActivity, useActivityRoute, useActivitySamples } from '../activities/useActivities'
import { ActivityLoadCard } from '../analytics/ActivityLoadCard'
import { LineChart } from '../components/charts/LineChart'
import { RouteSketch } from '../components/charts/RouteSketch'
import {
  formatDateTime, formatDistance, formatDuration, formatPace, formatPaceOrSpeed, formatSpeed, humanize, usesPace,
} from '../lib/format'
import { NotFoundError } from '../lib/http'

function Stat({ label, value }: { label: string; value: string }) {
  return (
    <div className="stat">
      <div className="stat-title">{label}</div>
      <div className="stat-value text-2xl">{value}</div>
    </div>
  )
}

export default function ActivityDetailPage() {
  const { id = '' } = useParams()
  const activity = useActivity(id)
  const samples = useActivitySamples(id)
  const route = useActivityRoute(id, activity.data?.hasGps ?? false)

  if (activity.isPending) return <span className="loading loading-spinner" />
  if (activity.error instanceof NotFoundError) {
    return (
      <div className="flex flex-col items-start gap-3">
        <p>This activity doesn't exist.</p>
        <Link to="/activities" className="btn btn-sm">Back to activities</Link>
      </div>
    )
  }
  if (activity.isError) return <div role="alert" className="alert alert-error">Could not load the activity.</div>

  const { summary, hasHeartRate } = activity.data
  const pace = usesPace(summary.sport)
  const points = samples.data ?? []
  const xs = points.map((p) => p.offsetSeconds)

  // Very slow points (standing still) would squash the pace chart, so hide them.
  const paceOrSpeed = points.map((p) => {
    if (p.speedMps == null || p.speedMps < 0.5) return null
    return pace ? 1000 / p.speedMps : p.speedMps * 3.6
  })

  return (
    <div className="flex max-w-5xl flex-col gap-6">
      <div>
        <Link to="/activities" className="link link-hover text-sm opacity-70">← Activities</Link>
        <h1 className="mt-1 text-2xl font-bold">
          {summary.sport}
          {summary.subSport && summary.subSport !== 'Generic' && (
            <span className="ml-2 text-lg font-normal opacity-60">{humanize(summary.subSport)}</span>
          )}
        </h1>
        <p className="opacity-70">{formatDateTime(summary.startedAt)}</p>
      </div>

      <div className="stats stats-vertical bg-base-100 shadow sm:stats-horizontal">
        <Stat label="Distance" value={formatDistance(summary.distanceMeters)} />
        <Stat label="Moving time" value={formatDuration(summary.timerSeconds)} />
        <Stat label={pace ? 'Avg pace' : 'Avg speed'} value={formatPaceOrSpeed(summary.sport, summary.averageSpeedMps)} />
        <Stat label="Avg / max HR" value={`${summary.averageHeartRate ?? '–'} / ${summary.maxHeartRate ?? '–'}`} />
      </div>

      {summary.elapsedSeconds - summary.timerSeconds > 30 && (
        <p className="text-sm opacity-70">
          Paused for {formatDuration(summary.elapsedSeconds - summary.timerSeconds)} (total {formatDuration(summary.elapsedSeconds)}).
        </p>
      )}

      <ActivityLoadCard activityId={id} />

      <div className="card bg-base-100 shadow">
        <div className="card-body gap-6">
          {samples.isPending && <span className="loading loading-spinner" />}
          {hasHeartRate && (
            <LineChart
              title="Heart rate (bpm)"
              xs={xs}
              ys={points.map((p) => p.heartRate)}
              formatX={formatDuration}
              formatY={(v) => String(Math.round(v))}
              colorClass="text-error"
            />
          )}
          <LineChart
            title={pace ? 'Pace' : 'Speed'}
            xs={xs}
            ys={paceOrSpeed}
            formatX={formatDuration}
            formatY={(v) => (pace ? formatPace(1000 / v) : formatSpeed(v / 3.6))}
            invertY={pace}
            colorClass="text-primary"
          />
          <LineChart
            title="Elevation (m)"
            xs={xs}
            ys={points.map((p) => p.altitudeMeters)}
            formatX={formatDuration}
            formatY={(v) => String(Math.round(v))}
            colorClass="text-success"
          />
        </div>
      </div>

      {route.data && route.data.length > 1 && (
        <div className="card bg-base-100 shadow">
          <div className="card-body">
            <h2 className="card-title text-base">Route</h2>
            <RouteSketch route={route.data} />
          </div>
        </div>
      )}
    </div>
  )
}

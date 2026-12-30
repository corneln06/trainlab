import { useState } from 'react'
import { Link } from 'react-router'
import { PAGE_SIZE, useActivityPage } from '../activities/useActivities'
import { formatDateTime, formatDistance, formatDuration, formatPaceOrSpeed, humanize } from '../lib/format'

const sportFilters: { label: string; value: string | null }[] = [
  { label: 'All', value: null },
  { label: 'Running', value: 'Running' },
  { label: 'Cycling', value: 'Cycling' },
  { label: 'Swimming', value: 'Swimming' },
]

export default function ActivitiesPage() {
  const [page, setPage] = useState(1)
  const [sport, setSport] = useState<string | null>(null)
  const { data, isPending, isError, isPlaceholderData } = useActivityPage(page, sport)

  const lastPage = data ? Math.max(1, Math.ceil(data.totalCount / PAGE_SIZE)) : 1

  return (
    <div className="mx-auto flex max-w-5xl flex-col gap-6">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold">Activities</h1>
          {data && <p className="mt-1 opacity-70">{data.totalCount} activities</p>}
        </div>
        <div role="tablist" className="tabs tabs-box">
          {sportFilters.map((f) => (
            <button
              key={f.label}
              role="tab"
              className={`tab ${sport === f.value ? 'tab-active' : ''}`}
              onClick={() => {
                setSport(f.value)
                setPage(1)
              }}
            >
              {f.label}
            </button>
          ))}
        </div>
      </div>

      {isPending && <span className="loading loading-spinner" />}
      {isError && <div role="alert" className="alert alert-error">Could not load your activities.</div>}

      {data && data.items.length === 0 && (
        <div className="rounded-box border border-dashed border-base-300 p-10 text-center">
          <p className="font-medium">No activities yet.</p>
          <Link to="/import" className="btn btn-primary btn-sm mt-3">Import .fit files</Link>
        </div>
      )}

      {data && data.items.length > 0 && (
        <div className={`panel overflow-x-auto ${isPlaceholderData ? 'opacity-60' : ''}`}>
          <table className="table">
            <thead>
              <tr>
                <th>Date</th>
                <th>Sport</th>
                <th className="text-right">Distance</th>
                <th className="text-right">Moving time</th>
                <th className="text-right">Pace / speed</th>
                <th className="text-right">Avg HR</th>
              </tr>
            </thead>
            <tbody>
              {data.items.map((a) => (
                <tr key={a.id} className="hover:bg-base-200">
                  <td>
                    <Link to={`/activities/${a.id}`} className="link link-hover font-medium">
                      {formatDateTime(a.startedAt)}
                    </Link>
                  </td>
                  <td>
                    {a.sport}
                    {a.subSport && a.subSport !== 'Generic' && (
                      <span className="ml-1 text-sm opacity-60">· {humanize(a.subSport)}</span>
                    )}
                  </td>
                  <td className="text-right">{formatDistance(a.distanceMeters)}</td>
                  <td className="text-right">{formatDuration(a.timerSeconds)}</td>
                  <td className="text-right">{formatPaceOrSpeed(a.sport, a.averageSpeedMps)}</td>
                  <td className="text-right">{a.averageHeartRate ?? '–'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {data && lastPage > 1 && (
        <div className="join self-center">
          <button className="join-item btn" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>«</button>
          <span className="join-item btn btn-disabled">Page {page} of {lastPage}</span>
          <button className="join-item btn" disabled={page >= lastPage} onClick={() => setPage((p) => p + 1)}>»</button>
        </div>
      )}
    </div>
  )
}

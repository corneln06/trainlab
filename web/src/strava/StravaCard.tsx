import { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router'

import { formatDateTime } from '../lib/format'
import { connectResultText, useStravaDisconnect, useStravaStatus, useStravaSync } from './useStrava'

const alertClass = { success: 'alert-success', warning: 'alert-warning', error: 'alert-error' } as const

/** Connect, sync and disconnect Strava. The connect button is a plain link: the OAuth flow needs full page navigations. */
export default function StravaCard() {
  const status = useStravaStatus()
  const sync = useStravaSync()
  const disconnect = useStravaDisconnect()
  const [searchParams, setSearchParams] = useSearchParams()
  // The result of the OAuth round trip (?strava=connected etc.), read once on arrival.
  const [result] = useState(() => searchParams.get('strava'))

  // Then clean the URL so a reload doesn't show the message again.
  useEffect(() => {
    if (searchParams.has('strava')) {
      searchParams.delete('strava')
      setSearchParams(searchParams, { replace: true })
    }
  }, [searchParams, setSearchParams])

  const message = result ? connectResultText[result] : undefined
  const data = status.data

  return (
    <div className="card panel">
      <div className="card-body gap-4">
        <h2 className="card-title text-base">Strava</h2>

        {message && (
          <div role="alert" className={`alert ${alertClass[message.tone]}`}>
            {message.text}
          </div>
        )}

        {status.isPending && <span className="loading loading-spinner" />}
        {status.isError && <div role="alert" className="alert alert-error">Could not load the Strava status.</div>}

        {data && !data.configured && (
          <p className="text-sm opacity-70">
            Strava sync isn't set up on this server. Add <code>Strava:ClientId</code> and{' '}
            <code>Strava:ClientSecret</code> to the API's user-secrets and restart it.
          </p>
        )}

        {data?.configured && !data.connected && (
          <>
            <p className="text-sm opacity-70">
              Bring in your Strava activities automatically. Workouts that are already here from a FIT file are
              skipped, so nothing is counted twice.
            </p>
            <div>
              <a href="/api/strava/connect" className="btn btn-primary">Connect Strava</a>
            </div>
          </>
        )}

        {data?.connected && (
          <>
            <div className="text-sm">
              Connected as <span className="font-semibold">{data.athleteName ?? 'your Strava account'}</span>
              {data.lastSyncedAt && <span className="opacity-70"> · last synced {formatDateTime(data.lastSyncedAt)}</span>}
            </div>

            <div className="flex flex-wrap gap-8">
              <Stat value={data.imported} label="imported" />
              <Stat value={data.duplicates} label="already here" />
              <Stat value={data.skipped} label="skipped (manual)" />
            </div>

            {data.lastError && <div role="alert" className="alert alert-warning">{data.lastError}</div>}
            {sync.isError && <div role="alert" className="alert alert-error">{sync.error.message}</div>}
            {disconnect.isError && <div role="alert" className="alert alert-error">{disconnect.error.message}</div>}

            <div className="flex flex-wrap gap-2">
              <button
                className="btn btn-primary btn-sm"
                onClick={() => sync.mutate()}
                disabled={data.syncing || sync.isPending}
              >
                {data.syncing && <span className="loading loading-spinner loading-xs" />}
                {data.syncing ? 'Syncing' : 'Sync now'}
              </button>
              <button
                className="btn btn-ghost btn-sm"
                onClick={() => {
                  if (window.confirm('Disconnect Strava? Activities already imported stay in TrainLab.')) disconnect.mutate()
                }}
                disabled={disconnect.isPending}
              >
                Disconnect
              </button>
            </div>
            <p className="text-xs opacity-60">New activities are checked every 30 minutes.</p>
          </>
        )}
      </div>
    </div>
  )
}

function Stat({ value, label }: { value: number; label: string }) {
  return (
    <div>
      <div className="text-2xl font-bold tabular-nums">{value}</div>
      <div className="text-sm opacity-70">{label}</div>
    </div>
  )
}

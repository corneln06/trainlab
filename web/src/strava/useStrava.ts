import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import { getJson } from '../lib/http'

export interface StravaStatus {
  configured: boolean
  connected: boolean
  athleteName: string | null
  connectedAt: string | null
  lastSyncedAt: string | null
  syncing: boolean
  lastError: string | null
  imported: number
  duplicates: number
  skipped: number
}

const statusKey = ['strava', 'status']

/** Connection status; polls every 2 s while a sync is running so the counts move. */
export function useStravaStatus() {
  return useQuery({
    queryKey: statusKey,
    queryFn: () => getJson<StravaStatus>('/api/strava/status'),
    refetchInterval: (query) => (query.state.data?.syncing ? 2000 : false),
  })
}

export function useStravaSync() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async () => {
      const response = await fetch('/api/strava/sync', { method: 'POST' })
      if (!response.ok) throw new Error(`Could not start the sync (${response.status}).`)
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: statusKey }),
  })
}

export function useStravaDisconnect() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async () => {
      const response = await fetch('/api/strava/connection', { method: 'DELETE' })
      if (!response.ok) throw new Error(`Could not disconnect Strava (${response.status}).`)
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: statusKey }),
  })
}

/** Messages for the ?strava=… result the API redirects back with. */
export const connectResultText: Record<string, { tone: 'success' | 'warning' | 'error'; text: string }> = {
  connected: { tone: 'success', text: 'Strava connected. Your activities are being synced.' },
  denied: { tone: 'warning', text: 'Strava was not connected: access was declined.' },
  'missing-permission': {
    tone: 'warning',
    text: 'Strava was connected without access to your activities. Connect again and keep "View data about your activities" ticked.',
  },
  'invalid-state': { tone: 'error', text: 'The Strava sign-in expired or came from another browser. Please try again.' },
  'linked-to-another-account': { tone: 'error', text: 'This Strava account is already connected to another TrainLab account.' },
  'not-configured': { tone: 'error', text: 'Strava is not set up on this server yet.' },
  error: { tone: 'error', text: 'Strava could not be reached. Please try again.' },
}

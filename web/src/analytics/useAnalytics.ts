import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getJson } from '../lib/http'
import type { ActivityLoad, PmcDay, Week } from './analyticsTypes'

export function useActivityLoad(activityId: string) {
  return useQuery({
    queryKey: ['analytics', 'activity', activityId],
    queryFn: () => getJson<ActivityLoad>(`/api/analytics/activities/${activityId}`),
    retry: false, // 404 just means "not calculated"
  })
}

export function usePmc(days: number) {
  return useQuery({
    queryKey: ['analytics', 'pmc', days],
    queryFn: () => getJson<PmcDay[]>(`/api/analytics/pmc?days=${days}`),
  })
}

export function useWeekly(weeks: number) {
  return useQuery({
    queryKey: ['analytics', 'weekly', weeks],
    queryFn: () => getJson<Week[]>(`/api/analytics/weekly?weeks=${weeks}`),
  })
}

interface RecalculationStatus {
  pending: boolean
}

/**
 * Asks the server to recalculate all activities (e.g. after setting zones), then
 * polls until the background worker has picked it up and refreshes the charts.
 */
export function useRecalculate() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async () => {
      const response = await fetch('/api/analytics/recalculate', { method: 'POST' })
      if (!response.ok) throw new Error(`Could not start the recalculation (${response.status}).`)

      // Wait while the request is still queued; the worker then runs through the history.
      for (let i = 0; i < 60; i++) {
        await new Promise((resolve) => setTimeout(resolve, 1000))
        const status = await getJson<RecalculationStatus>('/api/analytics/recalculate')
        if (!status.pending) break
      }
      await new Promise((resolve) => setTimeout(resolve, 1500))
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['analytics'] }),
  })
}

import { useQuery } from '@tanstack/react-query'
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

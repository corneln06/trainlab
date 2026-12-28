import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { getJson } from '../lib/http'
import type { ActivityDetail, ActivityPage, SamplePoint } from './activityTypes'

export const PAGE_SIZE = 20

export function useActivityPage(page: number, sport: string | null) {
  return useQuery({
    queryKey: ['activities', 'list', page, sport],
    queryFn: () => {
      const params = new URLSearchParams({ page: String(page), pageSize: String(PAGE_SIZE) })
      if (sport) params.set('sport', sport)
      return getJson<ActivityPage>(`/api/activities?${params}`)
    },
    placeholderData: keepPreviousData, // keep the old page visible while the next one loads
  })
}

export function useActivity(id: string) {
  return useQuery({
    queryKey: ['activities', id],
    queryFn: () => getJson<ActivityDetail>(`/api/activities/${id}`),
  })
}

export function useActivitySamples(id: string) {
  return useQuery({
    queryKey: ['activities', id, 'samples'],
    queryFn: () => getJson<SamplePoint[]>(`/api/activities/${id}/samples?maxPoints=800`),
  })
}

export function useActivityRoute(id: string, enabled: boolean) {
  return useQuery({
    queryKey: ['activities', id, 'route'],
    queryFn: () => getJson<[number, number][]>(`/api/activities/${id}/route?maxPoints=1500`),
    enabled,
  })
}

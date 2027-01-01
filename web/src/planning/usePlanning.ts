import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import type { ActivityPage } from '../activities/activityTypes'
import { getJson } from '../lib/http'
import { ValidationError } from '../profile/useProfile'
import { addDays, fromIsoDate } from './dates'
import type { PlannedWorkout, PlannedWorkoutRequest } from './types'

const plannedKey = ['planning', 'workouts']

export function usePlannedWorkouts(from: string, to: string) {
  return useQuery({
    queryKey: [...plannedKey, from, to],
    queryFn: () => getJson<PlannedWorkout[]>(`/api/planning/workouts?from=${from}&to=${to}`),
  })
}

/** Activities that started on the given local days (the calendar shows unplanned ones too). */
export function useActivitiesBetween(from: string, to: string) {
  return useQuery({
    queryKey: ['activities', 'between', from, to],
    queryFn: () => {
      const end = addDays(to, 1)
      const params = new URLSearchParams({
        from: `${from}T00:00:00${localOffset(from)}`,
        to: `${end}T00:00:00${localOffset(end)}`,
        pageSize: '100',
      })
      return getJson<ActivityPage>(`/api/activities?${params}`)
    },
  })
}

/** "+01:00" for the browser's offset on that day, so the window starts at local midnight. */
function localOffset(isoDate: string): string {
  const minutes = -fromIsoDate(isoDate).getTimezoneOffset()
  const sign = minutes >= 0 ? '+' : '-'
  const abs = Math.abs(minutes)
  return `${sign}${String(Math.floor(abs / 60)).padStart(2, '0')}:${String(abs % 60).padStart(2, '0')}`
}

async function send(url: string, method: string, body?: unknown): Promise<Response> {
  const response = await fetch(url, {
    method,
    headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
    body: body === undefined ? undefined : JSON.stringify(body),
  })
  if (response.status === 400) {
    const problem = (await response.json().catch(() => ({}))) as { errors?: Record<string, string[]> }
    throw new ValidationError(problem.errors ?? {})
  }
  if (!response.ok) throw new Error(`Request failed (${response.status}).`)
  return response
}

export function useSaveWorkout() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async ({ id, request }: { id?: string; request: PlannedWorkoutRequest }) => {
      const response = id
        ? await send(`/api/planning/workouts/${id}`, 'PUT', request)
        : await send('/api/planning/workouts', 'POST', request)
      return (await response.json()) as PlannedWorkout
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: plannedKey }),
  })
}

export function useDeleteWorkout() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => send(`/api/planning/workouts/${id}`, 'DELETE'),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: plannedKey }),
  })
}

export function useSetWorkoutStatus() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, status }: { id: string; status: 'Planned' | 'Skipped' }) =>
      send(`/api/planning/workouts/${id}/status`, 'POST', { status }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: plannedKey }),
  })
}

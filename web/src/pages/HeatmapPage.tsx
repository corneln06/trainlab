import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { getJson } from '../lib/http'
import type { Heatmap } from '../maps/heatmap'
import { HeatmapView } from '../maps/HeatmapView'

const sports: { label: string; value: string | null }[] = [
  { label: 'All', value: null },
  { label: 'Running', value: 'Running' },
  { label: 'Cycling', value: 'Cycling' },
]

export default function HeatmapPage() {
  const [sport, setSport] = useState<string | null>(null)
  const { data, isPending, isError } = useQuery({
    queryKey: ['heatmap', sport],
    queryFn: () => getJson<Heatmap>(`/api/maps/heatmap${sport ? `?sport=${sport}` : ''}`),
  })

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold">Heatmap</h1>
          <p className="mt-1 opacity-70">
            {data ? `${data.activities} activities with GPS. ` : ''}
            The first and last 300 m of every route are hidden, so your home doesn't show.
          </p>
        </div>
        <div role="tablist" className="tabs tabs-box">
          {sports.map((s) => (
            <button
              key={s.label}
              role="tab"
              className={`tab ${sport === s.value ? 'tab-active' : ''}`}
              onClick={() => setSport(s.value)}
            >
              {s.label}
            </button>
          ))}
        </div>
      </div>

      {isPending && <span className="loading loading-spinner" />}
      {isError && <div role="alert" className="alert alert-error">Could not load the heatmap.</div>}
      {data && <HeatmapView cells={data.cells} />}
    </div>
  )
}

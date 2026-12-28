import { Link } from 'react-router'
import { formatDuration } from '../lib/format'
import { describeDecoupling, loadMethodLabel } from './analyticsText'
import { useActivityLoad } from './useAnalytics'

const zoneColors = ['bg-base-300', 'bg-info', 'bg-success', 'bg-warning', 'bg-orange-500', 'bg-error', 'bg-red-800']

/** Training load, intensity, decoupling and time in zones for one activity. */
export function ActivityLoadCard({ activityId }: { activityId: string }) {
  const { data } = useActivityLoad(activityId)
  if (!data) return null

  const totalZoneSeconds = data.timeInZones.reduce((sum, z) => sum + z.seconds, 0)

  return (
    <div className="card bg-base-100 shadow">
      <div className="card-body gap-4">
        <h2 className="card-title text-base">Training effect</h2>

        {data.load == null ? (
          <p className="text-sm opacity-70">
            No training load yet: add your threshold heart rate on the <Link to="/zones" className="link">Zones</Link> page.
            New imports will use it.
          </p>
        ) : (
          <div className="flex flex-wrap gap-8">
            <div>
              <div className="text-3xl font-bold">{Math.round(data.load)}</div>
              <div className="text-sm opacity-70">load ({loadMethodLabel[data.loadMethod ?? '']})</div>
            </div>
            {data.intensityFactor != null && (
              <div>
                <div className="text-3xl font-bold">{data.intensityFactor.toFixed(2)}</div>
                <div className="text-sm opacity-70">intensity (avg HR / LTHR)</div>
              </div>
            )}
            {data.decouplingPercent != null && (
              <div>
                <div className="text-3xl font-bold">{data.decouplingPercent.toFixed(1)} %</div>
                <div className="text-sm opacity-70">{describeDecoupling(data.decouplingPercent)}</div>
              </div>
            )}
          </div>
        )}

        {totalZoneSeconds > 0 && (
          <div>
            <p className="mb-2 text-sm font-semibold">Time in zones</p>
            <div className="flex h-4 w-full overflow-hidden rounded">
              {data.timeInZones.map((z, i) => (
                <div
                  key={z.zone}
                  className={zoneColors[i] ?? 'bg-neutral'}
                  style={{ width: `${(z.seconds / totalZoneSeconds) * 100}%` }}
                  title={`${z.zone}: ${formatDuration(z.seconds)}`}
                />
              ))}
            </div>
            <div className="mt-2 flex flex-wrap gap-x-4 gap-y-1 text-xs opacity-80">
              {data.timeInZones.map((z) => (
                <span key={z.zone}>
                  {z.zone} {formatDuration(z.seconds)}
                </span>
              ))}
            </div>
          </div>
        )}
      </div>
    </div>
  )
}

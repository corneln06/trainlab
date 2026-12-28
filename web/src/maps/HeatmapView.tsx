import { useEffect, useRef } from 'react'
import L from 'leaflet'
import 'leaflet/dist/leaflet.css'
import { boundsOf, intensity, type HeatCell } from './heatmap'

/**
 * Leaflet map with OpenStreetMap tiles; each heatmap cell is a small circle on a
 * canvas layer (canvas stays fast with thousands of markers, SVG would not).
 */
export function HeatmapView({ cells }: { cells: readonly HeatCell[] }) {
  const container = useRef<HTMLDivElement>(null)
  const map = useRef<L.Map | null>(null)
  const layer = useRef<L.LayerGroup | null>(null)

  // Create the map once.
  useEffect(() => {
    if (!container.current) return
    const m = L.map(container.current, { preferCanvas: true }).setView([55.86, 9.85], 12)
    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
      maxZoom: 18,
      attribution: '&copy; OpenStreetMap contributors',
    }).addTo(m)
    map.current = m
    layer.current = L.layerGroup().addTo(m)
    return () => {
      m.remove()
      map.current = null
    }
  }, [])

  // Redraw when the data changes.
  useEffect(() => {
    const m = map.current
    const group = layer.current
    if (!m || !group) return

    group.clearLayers()
    const maxCount = Math.max(1, ...cells.map((c) => c.count))
    const renderer = L.canvas()
    for (const cell of cells) {
      const t = intensity(cell.count, maxCount)
      L.circleMarker([cell.lat, cell.lon], {
        renderer,
        radius: 3 + t * 3,
        stroke: false,
        fillColor: '#ef4444',
        fillOpacity: 0.15 + t * 0.6,
      }).addTo(group)
    }

    const bounds = boundsOf(cells)
    if (bounds) m.fitBounds(bounds, { padding: [24, 24] })
  }, [cells])

  return <div ref={container} className="h-[70vh] w-full rounded-box" />
}

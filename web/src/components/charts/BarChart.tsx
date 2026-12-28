interface Bar {
  label: string
  value: number
  title?: string
}

/** Simple vertical bars, e.g. weekly training load. */
export function BarChart({ title, bars, height = 180 }: { title: string; bars: readonly Bar[]; height?: number }) {
  const max = Math.max(1, ...bars.map((b) => b.value))
  return (
    <figure className="w-full">
      <figcaption className="mb-2 text-sm font-semibold">{title}</figcaption>
      <div className="flex items-end gap-1" style={{ height }}>
        {bars.map((b) => (
          <div key={b.label} className="flex flex-1 flex-col items-center justify-end gap-1" title={b.title}>
            <span className="text-[10px] opacity-60">{b.value > 0 ? Math.round(b.value) : ''}</span>
            <div className="w-full rounded-t bg-primary" style={{ height: `${(b.value / max) * (height - 40)}px` }} />
            <span className="text-[10px] opacity-60">{b.label}</span>
          </div>
        ))}
      </div>
    </figure>
  )
}

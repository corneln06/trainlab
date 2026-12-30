import { useQuery } from '@tanstack/react-query'

async function fetchHealth(): Promise<string> {
  const response = await fetch('/health')
  if (response.status !== 200 && response.status !== 503) {
    throw Error(`Unexpected status ${response.status}`)
  }
  return response.text()
}

/** A small status light: green when the API and database are healthy. */
export default function HealthBadge() {
  const { data, isPending, isError } = useQuery({
    queryKey: ['health'],
    queryFn: fetchHealth,
    refetchInterval: 30_000,
  })

  const state = isPending ? 'checking' : isError ? 'offline' : data === 'Healthy' ? 'healthy' : 'degraded'
  const color = {
    checking: 'bg-base-content/40',
    offline: 'bg-error',
    healthy: 'bg-success',
    degraded: 'bg-warning',
  }[state]
  const label = {
    checking: 'Checking the server',
    offline: 'Server offline',
    healthy: 'Server online',
    degraded: 'Server degraded',
  }[state]

  return (
    <span className="flex items-center gap-2 px-2 text-xs opacity-80" title={label}>
      <span className={`h-2 w-2 rounded-full ${color} ${state === 'healthy' ? 'shadow-[0_0_8px] shadow-success/70' : ''}`} />
      <span className="hidden md:inline">{label}</span>
    </span>
  )
}

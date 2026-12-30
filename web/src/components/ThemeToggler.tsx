import { useEffect, useState } from 'react'

type Theme = 'trainlab-night' | 'trainlab-day'

function initialTheme(): Theme {
  const saved = localStorage.getItem('theme')
  if (saved === 'trainlab-night' || saved === 'trainlab-day') return saved
  if (saved === 'light') return 'trainlab-day' // older saved values
  if (saved === 'dark') return 'trainlab-night'
  return window.matchMedia('(prefers-color-scheme: light)').matches ? 'trainlab-day' : 'trainlab-night'
}

export default function ThemeToggle() {
  const [theme, setTheme] = useState<Theme>(initialTheme)

  useEffect(() => {
    document.documentElement.dataset.theme = theme
    localStorage.setItem('theme', theme)
  }, [theme])

  const night = theme === 'trainlab-night'
  return (
    <button
      className="btn btn-ghost btn-sm btn-square"
      onClick={() => setTheme(night ? 'trainlab-day' : 'trainlab-night')}
      aria-label={night ? 'Switch to day theme' : 'Switch to night theme'}
      title={night ? 'Day theme' : 'Night theme'}
    >
      {night ? (
        <svg viewBox="0 0 24 24" className="h-4 w-4" fill="none" stroke="currentColor" strokeWidth={1.8}>
          <circle cx="12" cy="12" r="4" />
          <path d="M12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4" />
        </svg>
      ) : (
        <svg viewBox="0 0 24 24" className="h-4 w-4" fill="none" stroke="currentColor" strokeWidth={1.8}>
          <path d="M20 14.5A8 8 0 1 1 9.5 4a6.5 6.5 0 0 0 10.5 10.5Z" />
        </svg>
      )}
    </button>
  )
}

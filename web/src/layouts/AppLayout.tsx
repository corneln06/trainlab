import { NavLink, Outlet } from 'react-router'
import HealthBadge from '../components/api/HealthBadge'
import { BrandMark } from '../components/BrandMark'
import { NavIcon } from '../components/NavIcon'
import ThemeToggle from '../components/ThemeToggler'
import UserMenu from '../components/UserMenu'

const groups = [
  {
    name: 'Training',
    links: [
      { to: '/', label: 'Dashboard', icon: 'dashboard' },
      { to: '/activities', label: 'Activities', icon: 'activities' },
      { to: '/calendar', label: 'Calendar', icon: 'calendar' },
      { to: '/analytics', label: 'Analytics', icon: 'analytics' },
      { to: '/heatmap', label: 'Heatmap', icon: 'heatmap' },
    ],
  },
  {
    name: 'Setup',
    links: [
      { to: '/import', label: 'Import', icon: 'import' },
      { to: '/zones', label: 'Zones', icon: 'zones' },
      { to: '/settings', label: 'Settings', icon: 'settings' },
    ],
  },
]

export default function AppLayout() {
  return (
    <div className="drawer lg:drawer-open">
      <input id="nav-drawer" type="checkbox" className="drawer-toggle" />

      <div className="drawer-content backdrop flex min-h-screen flex-col bg-base-200">
        <header className="sticky top-0 z-20 flex h-14 items-center gap-2 border-b border-base-300 bg-base-200/80 px-4 backdrop-blur">
          <label htmlFor="nav-drawer" className="btn btn-ghost btn-sm btn-square lg:hidden" aria-label="Open menu">
            <svg viewBox="0 0 24 24" className="h-5 w-5" fill="none" stroke="currentColor" strokeWidth={1.8}>
              <path d="M4 7h16M4 12h16M4 17h16" />
            </svg>
          </label>
          <div className="flex-1" />
          <HealthBadge />
          <ThemeToggle />
          <UserMenu />
        </header>

        <main className="flex-1 px-4 py-8 sm:px-8">
          <Outlet />
        </main>
      </div>

      <div className="drawer-side z-30">
        <label htmlFor="nav-drawer" className="drawer-overlay" aria-label="Close menu" />
        <nav className="flex min-h-full w-60 flex-col gap-6 border-r border-base-300 bg-base-100 px-3 py-4">
          <div className="flex items-center gap-2 px-2">
            <BrandMark />
            <span className="text-lg font-semibold tracking-tight">TrainLab</span>
          </div>

          {groups.map((group) => (
            <div key={group.name}>
              <p className="mb-1 px-3 text-xs opacity-50">{group.name}</p>
              <ul className="flex flex-col gap-0.5">
                {group.links.map((link) => (
                  <li key={link.to}>
                    <NavLink
                      to={link.to}
                      end={link.to === '/'}
                      className={({ isActive }) =>
                        `relative flex items-center gap-3 rounded-lg px-3 py-2 text-sm transition-colors ${
                          isActive
                            ? 'bg-primary/10 text-primary before:absolute before:left-0 before:top-1.5 before:bottom-1.5 before:w-0.5 before:rounded-full before:bg-primary before:shadow-[0_0_8px] before:shadow-primary'
                            : 'opacity-75 hover:bg-base-200 hover:opacity-100'
                        }`
                      }
                    >
                      <NavIcon name={link.icon} />
                      {link.label}
                    </NavLink>
                  </li>
                ))}
              </ul>
            </div>
          ))}
        </nav>
      </div>
    </div>
  )
}

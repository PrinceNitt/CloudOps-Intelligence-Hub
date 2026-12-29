import { NavLink, Outlet } from 'react-router';
import { useAppServices } from '../../app/AppContext';
import { UserMenu } from './UserMenu';

export function AppShell() {
  const { config } = useAppServices();
  const navClass = ({ isActive }: { isActive: boolean }) =>
    `rounded-md px-3 py-2 text-sm font-medium ${isActive ? 'bg-slate-800 text-white' : 'text-slate-300 hover:bg-slate-700 hover:text-white'}`;

  return (
    <div className="min-h-screen">
      <header className="bg-slate-900">
        <div className="mx-auto flex h-14 max-w-6xl items-center justify-between px-4">
          <div className="flex items-center gap-6">
            <span className="text-sm font-semibold tracking-wide text-white">CloudOps Intelligence Hub</span>
            <nav className="flex gap-1">
              <NavLink to="/incidents" className={navClass}>
                Incidents
              </NavLink>
              <NavLink to="/investigations" className={navClass}>
                Investigations
              </NavLink>
              <NavLink to="/cloud" className={navClass}>
                Cloud
              </NavLink>
            </nav>
          </div>
          {config.auth ? (
            <UserMenu />
          ) : (
            <span className="rounded bg-amber-400 px-2 py-0.5 text-xs font-semibold text-slate-900">
              Auth disabled (local)
            </span>
          )}
        </div>
      </header>
      <main className="mx-auto max-w-6xl px-4 py-6">
        <Outlet />
      </main>
    </div>
  );
}

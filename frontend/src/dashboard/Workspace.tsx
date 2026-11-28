import { useSyncExternalStore } from 'react'
import { useMutation } from '@tanstack/react-query'
import { CalendarDays, ChevronRight, FolderClosed, LayoutDashboard, LogOut, PanelsTopLeft } from 'lucide-react'
import { api, ApiError, type Admin } from '../api'
import { Brand } from '../components/Brand'
import { Overview } from './Overview'
import { Clients } from '../clients/Clients'
import { MatterRegister } from '../matters/MatterRegister'
import { Users } from 'lucide-react'

const links = [
  { id: 'overview', label: 'Overview', icon: LayoutDashboard },
  { id: 'matters', label: 'Recent matters', icon: FolderClosed },
  { id: 'deadlines', label: 'Deadlines', icon: CalendarDays },
  { id: 'clients', label: 'Clients', icon: Users },
  { id: 'register', label: 'Matter register', icon: FolderClosed },
]
function subscribe(callback: () => void) {
  window.addEventListener('hashchange', callback)
  return () => window.removeEventListener('hashchange', callback)
}

export function Workspace({ admin, onLogout }: { admin: Admin; onLogout: () => void }) {
  const hash = useSyncExternalStore(subscribe, () => window.location.hash.slice(1) || 'overview')
  const logout = useMutation({ mutationFn: api.logout, onSuccess: onLogout,
    onError: error => { if (error instanceof ApiError && error.status === 401) onLogout() } })
  return <div className="workspace">
    <a href="#main" className="skip" onClick={event => {
      event.preventDefault()
      document.getElementById('main')?.focus()
    }}>Skip to workspace</a>
    <aside className="sidebar">
      <Brand />
      <div className="nav-title">Workspace</div>
      <nav aria-label="Workspace navigation">{links.map(({ id, label, icon: Icon }) =>
        <a key={id} href={'#' + id} className={hash === id ? 'selected' : ''} aria-current={hash === id ? 'location' : undefined}>
          <Icon size={18} /><span>{label}</span></a>)}</nav>
      <div className="account"><span className="avatar">{admin.displayName.split(' ').map(x => x[0]).slice(0, 2).join('')}</span>
        <div className="account-name"><b>{admin.displayName}</b><small>Administrator</small></div>
        <button className="icon-button logout" aria-label="Sign out" title="Sign out" disabled={logout.isPending} onClick={() => logout.mutate()}><LogOut size={17} /></button>
      </div>
      {logout.isError && <p className="error" role="alert">Couldn’t sign out. Try again.</p>}
    </aside>
    <div className="workspace-body"><header className="topbar"><PanelsTopLeft size={16} aria-hidden="true" /><span>Workspace</span><ChevronRight size={13} aria-hidden="true" /><b>{links.find(item => item.id === hash)?.label ?? 'Overview'}</b></header>
      <main id="main" tabIndex={-1} className="main">{hash === 'clients'
        ? <Clients onExpired={onLogout} /> : hash === 'register' ? <MatterRegister /> : <Overview admin={admin} />}</main>
    </div>
  </div>
}

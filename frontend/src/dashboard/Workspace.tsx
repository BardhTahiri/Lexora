import { useEffect, useRef, useState, useSyncExternalStore } from 'react'
import { useMutation } from '@tanstack/react-query'
import { CalendarDays, ChevronRight, FolderClosed, LayoutDashboard, LogOut, Menu, PanelsTopLeft, Users, X } from 'lucide-react'
import { api, ApiError, type Admin } from '../api'
import { Brand } from '../components/Brand'
import { Overview } from './Overview'
import { NotificationBell } from './Notifications'
import { Clients } from '../clients/Clients'
import { MatterRegister } from '../matters/MatterRegister'
import { MatterWorkspace } from '../matters/MatterWorkspace'
import '../workspace.css'

const groups = [
  { title: 'Workspace', links: [
    { id: 'overview', label: 'Overview', icon: LayoutDashboard },
    { id: 'register', label: 'Matter register', icon: FolderClosed },
    { id: 'clients', label: 'Clients', icon: Users },
  ] },
  { title: 'Practice brief', links: [
    { id: 'matters', label: 'Recent matters', icon: FolderClosed },
    { id: 'deadlines', label: 'Deadlines', icon: CalendarDays },
  ] },
]

function subscribe(callback: () => void) {
  window.addEventListener('hashchange', callback)
  return () => window.removeEventListener('hashchange', callback)
}

export function Workspace({ admin, onLogout }: { admin: Admin; onLogout: () => void }) {
  const hash = useSyncExternalStore(subscribe, () => window.location.hash.slice(1) || 'overview')
  const [route, matterId, section] = hash.split('/')
  const [menuOpen, setMenuOpen] = useState(false)
  const menuButton = useRef<HTMLButtonElement>(null)
  const main = useRef<HTMLElement>(null)
  const previousRoute = useRef('')
  const active = route === 'matter' ? 'register' : route
  const label = groups.flatMap(group => group.links).find(item => item.id === active)?.label ?? 'Overview'
  const logout = useMutation({
    mutationFn: api.logout, onSuccess: onLogout,
    onError: error => { if (error instanceof ApiError && error.status === 401) onLogout() },
  })
  const pageKey = route === 'matter' ? matterId : route
  useEffect(() => {
    if (route === 'matters' || route === 'deadlines') {
      document.getElementById(route)?.focus()
    } else if (previousRoute.current !== pageKey) {
      main.current?.focus({ preventScroll: true })
      window.scrollTo(0, 0)
    }
    previousRoute.current = pageKey
  }, [route, pageKey])

  return <div className="workspace work-shell">
    <a href="#main" className="skip" onClick={event => { event.preventDefault(); main.current?.focus() }}>Skip to workspace</a>
    <aside className="sidebar work-sidebar" onKeyDown={event => {
      if (event.key === 'Escape' && menuOpen) { setMenuOpen(false); menuButton.current?.focus() }
    }}>
      <div className="work-sidebar-head">
        <a href="#overview" aria-label="Lexora workspace" onClick={() => setMenuOpen(false)}><Brand /></a>
        <button ref={menuButton} className="icon-button work-nav-toggle" aria-label={menuOpen ? 'Close workspace menu' : 'Open workspace menu'}
          aria-expanded={menuOpen} aria-controls="work-nav" onClick={() => setMenuOpen(!menuOpen)}>
          {menuOpen ? <X size={20} aria-hidden="true" /> : <Menu size={20} aria-hidden="true" />}
        </button>
      </div>
      <nav id="work-nav" aria-label="Workspace navigation" className={menuOpen ? 'is-open' : undefined}>
        {groups.map(group => <div className="work-nav-group" key={group.title}>
          <div className="nav-title">{group.title}</div>
          {group.links.map(({ id, label, icon: Icon }) => <a key={id} href={'#' + id}
            className={active === id ? 'selected' : undefined}
            aria-current={active === id ? 'location' : undefined} onClick={() => setMenuOpen(false)}>
            <Icon size={17} aria-hidden="true" /><span>{label}</span>
          </a>)}
        </div>)}
      </nav>
      <div className="account">
        <span className="avatar" aria-hidden="true">{admin.displayName.split(' ').map(x => x[0]).slice(0, 2).join('')}</span>
        <div className="account-name"><b>{admin.displayName}</b><small>Administrator</small></div>
        <button className="icon-button logout" aria-label="Sign out" title="Sign out" disabled={logout.isPending}
          onClick={() => logout.mutate()}><LogOut size={17} aria-hidden="true" /></button>
      </div>
      {logout.isError && <p className="error" role="alert">Couldn’t sign out. Try again.</p>}
    </aside>
    <div className="workspace-body">
      <header className="topbar work-topbar">
        <nav aria-label="Breadcrumb"><PanelsTopLeft size={16} aria-hidden="true" />
          <a href="#overview">Workspace</a><ChevronRight size={13} aria-hidden="true" />
          {route === 'matter' ? <><a href="#register">Matter register</a><ChevronRight size={13} aria-hidden="true" /><span aria-current="page">Matter file</span></>
            : <span aria-current="page">{label}</span>}
        </nav>
        <a className="topbar-home" href="/">Lexora home</a>
        <NotificationBell />
      </header>
      <main ref={main} id="main" tabIndex={-1} className="main work-main">
        {route === 'clients' ? <Clients onExpired={onLogout} />
          : route === 'register' ? <MatterRegister onExpired={onLogout} />
          : route === 'matter' ? <MatterWorkspace key={matterId} matterId={matterId ?? ''} section={section} onExpired={onLogout} />
          : <Overview admin={admin} />}
      </main>
    </div>
  </div>
}

import { useRef, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { ArrowUpRight, CalendarDays, ChevronRight, Clock3, FolderOpen, UsersRound } from 'lucide-react'
import { api, type Admin, type Matter } from '../api'
import { dueLabel, formatDate, statusLabels } from '../format'
import { Feedback } from '../components/Feedback'
import { MatterDetail } from './MatterDetail'

export function Overview({ admin }: { admin: Admin }) {
  const query = useQuery({ queryKey: ['dashboard', admin.email], queryFn: ({ signal }) => api.dashboard(signal) })
  const [selected, setSelected] = useState<Matter | null>(null)
  const trigger = useRef<HTMLButtonElement | null>(null)
  function openMatter(matter: Matter, button: HTMLButtonElement) {
    trigger.current = button
    setSelected(matter)
  }
  if (query.isError) return <Feedback message="The practice overview couldn’t load." retry={() => void query.refetch()} />
  if (!query.data) return <Feedback message="Loading your workspace…" />
  const data = query.data
  const stats = [
    { icon: FolderOpen, label: 'Open matters', value: data.openMatters, context: 'Including matters in review', color: 'green' },
    { icon: UsersRound, label: 'Clients on file', value: data.clients, context: 'Across the practice', color: 'clay' },
    { icon: Clock3, label: 'Upcoming deadlines', value: data.dueInSevenDays, context: 'Due in the next 7 days', color: 'gold' },
  ]
  return <>
    <header className="overview-hero" id="overview" tabIndex={-1}>
      <div className="hero-photo" aria-hidden="true" />
      <div className="hero-text">
        <div className="hero-date"><span className="gold-rule" />{formatDate(data.asOf, { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' })}</div>
        <h1>Practice overview</h1><p>Welcome back, {admin.displayName.split(' ')[0]}. Here’s your matter brief.</p>
      </div>
    </header>
    <div className="stats grid gap-4 md:grid-cols-3">{stats.map(({ icon: Icon, label, value, context, color }) =>
      <section className="stat" key={label} aria-label={label}><div className="stat-heading"><h2>{label}</h2><span className={'stat-icon ' + color}><Icon size={18} /></span></div>
        <strong>{value}</strong><p>{context}</p></section>)}</div>
    <div className="workspace-grid">
      <section id="matters" tabIndex={-1} className="panel matters">
        <header className="panel-head"><h2>Recent matters</h2><FolderOpen className="panel-icon" size={21} /></header>
        {data.recentMatters.length === 0 ? <p className="empty">Your matter register is empty.</p> :
          <table><caption className="sr-only">Six most recently opened matters</caption>
            <thead><tr><th scope="col">Matter / Client</th><th scope="col">Status</th><th scope="col"><span className="sr-only">Details</span></th></tr></thead>
            <tbody>{data.recentMatters.map(m => <tr key={m.id}>
              <td><button onClick={event => openMatter(m, event.currentTarget)} className="matter-link">{m.title}</button><span className="row-sub">{m.reference}<span aria-hidden="true"> · </span>{m.client}</span></td>
              <td><span className={'badge ' + m.status}><i />{statusLabels[m.status]}</span></td>
              <td><button className="row-action" aria-label={'View ' + m.title} onClick={event => openMatter(m, event.currentTarget)}><ArrowUpRight size={16} /></button></td>
            </tr>)}</tbody></table>}
      </section>
      <section id="deadlines" tabIndex={-1} className="panel deadlines">
        <header className="panel-head"><h2>Next deadlines</h2><CalendarDays className="panel-icon" size={21} /></header>
        {!data.upcomingDeadlines.length ? <p className="empty">No upcoming matter deadlines.</p> :
          <ol>{data.upcomingDeadlines.map(m => <li key={m.id}><button className="deadline-row" onClick={event => openMatter(m, event.currentTarget)}>
            <time dateTime={m.deadline!} className="calendar-tile"><small>{formatDate(m.deadline!, { month: 'short' })}</small><strong>{formatDate(m.deadline!, { day: 'numeric' })}</strong></time>
            <span className="deadline-info"><small>{dueLabel(m.deadline!, data.asOf)}</small><b>{m.title}</b><span>{m.practice}</span></span>
            <ChevronRight size={15} /></button></li>)}</ol>}
      </section>
    </div>
    {selected && <MatterDetail matter={selected} onClose={() => {
      setSelected(null)
      trigger.current?.focus({ preventScroll: true })
    }} />}
  </>
}

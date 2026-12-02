import { useQuery } from '@tanstack/react-query'
import { ArrowUpRight, CalendarDays, Clock3, FolderOpen, UsersRound } from 'lucide-react'
import { api, type Admin } from '../api'
import { dueLabel, formatDate } from '../format'
import { ListFeedback, MatterStatus, PageHeader, Table } from '../components/WorkspaceUI'
import { PendingActions } from './PendingActions'

export function Overview({ admin }: { admin: Admin }) {
  const query = useQuery({
    queryKey: ['dashboard', admin.email], queryFn: ({ signal }) => api.dashboard(signal),
    refetchInterval: 15_000,
  })
  if (query.isError) return <ListFeedback title="The practice overview couldn’t load." retry={() => void query.refetch()} />
  if (!query.data) return <ListFeedback title="Loading your workspace…" loading />
  const data = query.data
  const metrics = [
    { icon: FolderOpen, label: 'Open matters', value: data.openMatters, context: 'Includes matters in review', href: '#register' },
    { icon: UsersRound, label: 'Clients on file', value: data.clients, context: 'Across the practice', href: '#clients' },
    { icon: Clock3, label: 'Upcoming deadlines', value: data.dueInSevenDays, context: 'In the next 7 days', href: '#deadlines' },
  ]
  return <div className="work-page" id="overview">
    <PageHeader title="Practice overview" description="Track active matters and upcoming deadlines."
      actions={<time className="work-today" dateTime={data.asOf}><CalendarDays size={16} aria-hidden="true" />
        {formatDate(data.asOf, { weekday: 'short', day: 'numeric', month: 'short', year: 'numeric' })}</time>} />
    <div className="work-metrics">{metrics.map(({ icon: Icon, label, value, context, href }) =>
      <a key={label} href={href}><Icon size={17} aria-hidden="true" /><div><h2>{label}</h2>
        <strong>{value}</strong><p>{context}</p></div><ArrowUpRight size={15} aria-hidden="true" /></a>)}</div>
    <div className="work-overview-grid">
      <section id="matters" tabIndex={-1} className="work-data-region" aria-labelledby="recent-heading">
        <header className="work-section-head"><h2 id="recent-heading">Recent matters</h2><a href="#register">View register<ArrowUpRight size={15} aria-hidden="true" /></a></header>
        {data.recentMatters.length === 0 ? <ListFeedback title="Your matter register is empty." /> :
          <Table label="Recently opened matters" columns={['Matter / Client', 'Status']}>
            {data.recentMatters.map(matter => <tr key={matter.id}>
              <td className="work-record"><a href={'#matter/' + matter.id}>{matter.title}</a><small>{matter.reference} · {matter.client}</small></td>
              <td><MatterStatus status={matter.status} /></td>
            </tr>)}
          </Table>}
      </section>
      <section id="deadlines" tabIndex={-1} className="work-data-region" aria-labelledby="deadlines-heading">
        <header className="work-section-head"><h2 id="deadlines-heading">Next deadlines</h2><CalendarDays size={17} aria-hidden="true" /></header>
        {data.upcomingDeadlines.length === 0 ? <ListFeedback title="No upcoming matter deadlines." /> :
          <ol className="work-deadline-list">{data.upcomingDeadlines.map(matter =>
            <li key={matter.id}><a href={'#matter/' + matter.id}>
              <time dateTime={matter.deadline!}><small>{formatDate(matter.deadline!, { month: 'short' })}</small>
                <strong>{formatDate(matter.deadline!, { day: 'numeric' })}</strong></time>
              <span><strong>{matter.title}</strong><small>{dueLabel(matter.deadline!, data.asOf)} · {matter.practice}</small></span>
              <ArrowUpRight size={15} aria-hidden="true" />
            </a></li>)}</ol>}
      </section>
    </div>
    <PendingActions items={data.pendingActions ?? []} today={data.asOf} />
  </div>
}

import { ArrowUpRight } from 'lucide-react'
import type { PendingActionGroup } from '../api'
import { dueLabel, formatDate } from '../format'
import { ListFeedback } from '../components/WorkspaceUI'

const groups = {
  review: { title: 'PDFs to review', action: 'Open requests', tab: 'requests' },
  task: { title: 'Open tasks', action: 'Open tasks', tab: 'tasks' },
  upload: { title: 'Awaiting client upload', action: 'Open requests', tab: 'requests' },
  signature: { title: 'Open signature requests', action: 'Open signatures', tab: 'signatures' },
} as const

export function PendingActions({ items, today }: { items: PendingActionGroup[]; today: string }) {
  return <section className="work-data-region work-pending" aria-labelledby="pending-heading">
    <header className="work-section-head"><h2 id="pending-heading">Pending actions</h2></header>
    {!items.some(group => group.count > 0) ? <ListFeedback title="No pending actions on active matters." />
      : <div className="work-pending-grid">{(['review', 'task', 'upload', 'signature'] as const).map(kind => {
        const group = items.find(item => item.kind === kind)
        const { title, action, tab } = groups[kind]
        return <div className="work-pending-group" key={kind}>
          <h3>{title} <span className="work-muted">({group?.count ?? 0})</span></h3>
          {!group?.items.length ? <p className="work-muted">None</p> : <>
            <ul className="work-inbox-list">{group.items.map(item => <li key={item.id}>
              <div><strong>{item.label}</strong><p className="work-muted">{item.matterTitle}</p>
                {item.dueDate && <p><time dateTime={item.dueDate}>{item.dueDate < today
                  ? 'Overdue · ' + formatDate(item.dueDate, { dateStyle: 'medium' }) : dueLabel(item.dueDate, today)}</time></p>}
                {item.expiresAt && <p className="work-muted">Expires <time dateTime={item.expiresAt}>
                  {formatDate(item.expiresAt, { dateStyle: 'medium', timeStyle: 'short' })} UTC
                </time></p>}
              </div>
              <a href={`#matter/${item.matterId}/${tab}`} aria-label={`${action} for ${item.label} in ${item.matterTitle}`}>
                {action} <ArrowUpRight size={14} aria-hidden="true" />
              </a>
            </li>)}</ul>
            {group.count > group.items.length && <p className="work-muted">Showing {group.items.length} of {group.count}.</p>}
          </>}
        </div>
      })}</div>}
  </section>
}

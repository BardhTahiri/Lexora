import { useEffect, useRef, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Activity, Archive, ArrowLeft, CalendarDays, CheckSquare, FileText, LayoutGrid, Pencil, PenLine, StickyNote } from 'lucide-react'
import { api, ApiError, type Matter } from '../api'
import { Deadline, Dialog, ListFeedback, MatterStatus, Priority, RowActions, Toast } from '../components/WorkspaceUI'
import { formatDate } from '../format'
import { MatterDocuments } from './MatterDocuments'
import { MatterNotes } from './MatterNotes'
import { MatterTasks } from './MatterTasks'
import { OpenMatter } from './OpenMatter'
import { MatterUploadRequests } from './MatterUploadRequests'
import { NotificationList } from '../dashboard/Notifications'

const sections = [
  { id: 'overview', label: 'Overview', icon: LayoutGrid },
  { id: 'documents', label: 'Documents', icon: FileText },
  { id: 'requests', label: 'Requests', icon: FileText },
  { id: 'signatures', label: 'Signatures', icon: PenLine },
  { id: 'tasks', label: 'Tasks', icon: CheckSquare },
  { id: 'notes', label: 'Notes', icon: StickyNote },
  { id: 'activity', label: 'Activity', icon: Activity },
]

export function MatterWorkspace({ matterId, section, onExpired }: {
  matterId: string; section?: string; onExpired: () => void
}) {
  const cache = useQueryClient()
  const valid = /^[a-f\d]{8}(-[a-f\d]{4}){3}-[a-f\d]{12}$/i.test(matterId)
  const matter = useQuery({
    queryKey: ['matters', 'detail', matterId],
    queryFn: ({ signal }) => api.matter(matterId, signal),
    enabled: valid,
  })
  const active = sections.find(item => item.id === section)?.id ?? 'overview'
  const [editing, setEditing] = useState(false)
  const [archiving, setArchiving] = useState(false)
  const [message, setMessage] = useState('')
  const archive = useMutation({
    mutationFn: () => api.archiveMatter(matterId),
    onSuccess: () => {
      window.location.hash = 'register'
      void cache.invalidateQueries({ queryKey: ['dashboard'] })
      void cache.invalidateQueries({ queryKey: ['matters'] })
    },
    onError: error => { if (error instanceof ApiError && error.status === 401) onExpired() },
  })
  const panel = useRef<HTMLDivElement>(null)
  const previous = useRef(active)
  useEffect(() => {
    if (previous.current !== active) panel.current?.focus({ preventScroll: true })
    previous.current = active
  }, [active])
  const record = matter.data

  return <article className="work-page work-matter">
    <a className="work-back" href="#register"><ArrowLeft size={16} aria-hidden="true" />Back to matters</a>
    {!valid || matter.error instanceof ApiError && matter.error.status === 404
      ? <ListFeedback title="Matter unavailable." description="This matter may have been archived or the address may be incorrect." />
      : matter.isError ? <ListFeedback title="Couldn’t open the matter." retry={() => void matter.refetch()} />
      : !record ? <ListFeedback title="Opening matter…" loading />
      : <>
        <header className="work-matter-head">
          <div className="work-matter-heading"><span className="work-reference">{record.reference}</span>
            <h1>{record.title}</h1><p>{record.client}<span aria-hidden="true"> / </span>{record.practice}</p>
          </div>
          <div className="work-actions">
            <button className="secondary" onClick={() => setEditing(true)}><Pencil size={15} aria-hidden="true" />Edit matter</button>
            <RowActions label="Matter actions"><button className="work-danger-text" onClick={() => { archive.reset(); setArchiving(true) }}>
              <Archive size={16} aria-hidden="true" />Archive matter
            </button></RowActions>
          </div>
          <div className="work-matter-meta"><MatterStatus status={record.status} /><Priority priority={record.priority} />
            <span><CalendarDays size={15} aria-hidden="true" />{record.deadline ? <Deadline matter={record} /> : 'No deadline'}</span>
          </div>
        </header>
        <nav className="work-tabs" aria-label="Matter sections">
          {sections.map(({ id, label, icon: Icon }) => <a key={id} href={'#matter/' + matterId + (id === 'overview' ? '' : '/' + id)}
            aria-current={id === active ? 'page' : undefined}><Icon size={16} aria-hidden="true" />{label}</a>)}
        </nav>
        <div tabIndex={-1} ref={panel} className="work-matter-panel">
          {active === 'overview' && <MatterSummary matter={record} />}
          {active === 'documents' && <MatterDocuments matterId={matterId} />}
          {active === 'requests' && <MatterUploadRequests matterId={matterId} />}
          {active === 'signatures' && <MatterDocuments matterId={matterId} signaturesOnly />}
          {active === 'tasks' && <MatterTasks matterId={matterId} />}
          {active === 'notes' && <MatterNotes matterId={matterId} />}
          {active === 'activity' && <section className="work-feature" aria-labelledby="activity-title">
            <header className="work-feature-head"><h2 id="activity-title">Client activity</h2></header>
            <NotificationList matterId={matterId} />
          </section>}
        </div>
        {editing && <OpenMatter matter={record} onCancel={() => setEditing(false)} onSaved={() => setMessage('Matter updated.')} onExpired={onExpired} />}
        {archiving && <Dialog title="Archive matter?" onClose={() => setArchiving(false)} locked={archive.isPending}>
          <p className="work-muted"><strong>{record.title}</strong> will be removed from the active register and upcoming deadlines. Its record is retained.</p>
          {archive.isError && <p role="alert">Couldn’t archive this matter. Try again.</p>}
          <div className="work-form-actions">
            <button className="secondary" disabled={archive.isPending} onClick={() => setArchiving(false)}>Cancel</button>
            <button className="work-danger" disabled={archive.isPending} onClick={() => archive.mutate()}>
              {archive.isPending ? 'Archiving…' : 'Confirm archive'}
            </button>
          </div>
        </Dialog>}
        <Toast message={message} onDismiss={() => setMessage('')} />
      </>}
  </article>
}

function MatterSummary({ matter }: { matter: Matter }) {
  const tasks = useQuery({ queryKey: ['tasks', matter.id, 1], queryFn: ({ signal }) => api.tasks(matter.id, 1, signal) })
  const notes = useQuery({ queryKey: ['notes', matter.id, 1], queryFn: ({ signal }) => api.notes(matter.id, 1, signal) })
  const outstanding = tasks.data?.items.filter(task => !task.completedAt).slice(0, 4)
  return <div className="work-summary-grid">
    <div className="work-summary-main">
      <section><h2>Matter summary</h2><p className="work-matter-description">{matter.summary}</p></section>
      <section><header className="work-section-head"><h2>Outstanding tasks</h2><a href={'#matter/' + matter.id + '/tasks'}>View tasks</a></header>
        {tasks.isPending ? <ListFeedback title="Loading tasks…" loading /> : tasks.isError
          ? <ListFeedback title="Couldn’t load tasks." retry={() => void tasks.refetch()} />
          : outstanding?.length ? <ul className="work-summary-list">{outstanding.map(task =>
            <li key={task.id}><CheckSquare size={16} aria-hidden="true" />{task.title}
              {task.dueDate && <time dateTime={task.dueDate}>{formatDate(task.dueDate, { dateStyle: 'medium' })}</time>}
            </li>)}</ul> : <p className="work-muted">{tasks.data.hasNext ? 'No outstanding tasks on the first page.' : 'No outstanding tasks.'}</p>}
      </section>
      <section><header className="work-section-head"><h2>Recent notes</h2><a href={'#matter/' + matter.id + '/notes'}>View notes</a></header>
        {notes.isPending ? <ListFeedback title="Loading notes…" loading /> : notes.isError
          ? <ListFeedback title="Couldn’t load notes." retry={() => void notes.refetch()} />
          : notes.data.items.length ? <ul className="work-summary-list">{notes.data.items.slice(0, 3).map(note =>
            <li key={note.id}><StickyNote size={16} aria-hidden="true" /><div><strong>{note.authorName}</strong><p>{note.body}</p></div>
              <time dateTime={note.createdAt}>{formatDate(note.createdAt, { dateStyle: 'medium' })}</time>
            </li>)}</ul> : <p className="work-muted">No internal notes yet.</p>}
      </section>
    </div>
    <aside className="work-matter-info" aria-label="Matter information">
      <h2>Matter information</h2>
      <dl>
        <div><dt>Reference</dt><dd>{matter.reference}</dd></div>
        <div><dt>Client</dt><dd>{matter.client}</dd></div>
        <div><dt>Practice area</dt><dd>{matter.practice}</dd></div>
        <div><dt>Opened</dt><dd><time dateTime={matter.openedAt}>{formatDate(matter.openedAt, { dateStyle: 'medium' })}</time></dd></div>
        <div><dt>Deadline</dt><dd>{matter.deadline ? <Deadline matter={matter} /> : 'None set'}</dd></div>
      </dl>
    </aside>
  </div>
}

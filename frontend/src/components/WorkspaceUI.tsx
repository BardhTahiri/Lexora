import { useEffect, useId, useRef, type ReactNode } from 'react'
import { Check, ChevronDown, ChevronLeft, ChevronRight, MoreHorizontal, Search, X } from 'lucide-react'
import type { Matter } from '../api'
import { formatDate, statusLabels } from '../format'

export function PageHeader({ title, description, actions }: { title: string; description: string; actions?: ReactNode }) {
  return <header className="work-page-head">
    <div><h1>{title}</h1><p>{description}</p></div>
    {actions && <div className="work-actions">{actions}</div>}
  </header>
}

export function SearchField({ label, value, onChange }: { label: string; value: string; onChange: (value: string) => void }) {
  const id = useId()
  return <div className="work-search">
    <label htmlFor={id} className="sr-only">{label}</label>
    <Search size={16} aria-hidden="true" />
    <input id={id} name="search" type="search" autoComplete="off" maxLength={160} value={value}
      placeholder={label} onChange={event => onChange(event.target.value)} />
  </div>
}

export function SelectField({ label, value, onChange, children }: {
  label: string; value: string; onChange: (value: string) => void; children: ReactNode
}) {
  return <label className="work-select"><span>{label}</span>
    <select value={value} onChange={event => onChange(event.target.value)}>{children}</select>
    <ChevronDown size={14} aria-hidden="true" />
  </label>
}

export function MatterStatus({ status }: { status: Matter['status'] }) {
  return <span className={'badge ' + status}><i aria-hidden="true" />{statusLabels[status]}</span>
}

export function Priority({ priority }: { priority: Matter['priority'] }) {
  return <span className={'work-priority ' + priority}>{priority === 'high' ? 'High' : 'Normal'}</span>
}

export function Deadline({ matter }: { matter: Matter }) {
  if (!matter.deadline) return <span className="work-muted">—</span>
  const overdue = matter.status !== 'closed' && matter.deadline < new Date().toISOString().slice(0, 10)
  return <span className={overdue ? 'work-overdue' : undefined}>
    <time dateTime={matter.deadline}>{formatDate(matter.deadline, { dateStyle: 'medium' })}</time>
    {overdue && <small>Overdue</small>}
  </span>
}

export function Table({ label, columns, children }: { label: string; columns: string[]; children: ReactNode }) {
  return <table className="work-table">
    <caption className="sr-only">{label}</caption>
    <thead><tr>{columns.map(column => <th scope="col" key={column}>{column}</th>)}</tr></thead>
    <tbody>{children}</tbody>
  </table>
}

export function Pagination({ label, page, hasNext, change }: {
  label: string; page: number; hasNext: boolean; change: (page: number) => void
}) {
  return <nav aria-label={label} className="work-pagination">
    <button className="secondary" disabled={page <= 1} onClick={() => change(page - 1)}><ChevronLeft size={15} aria-hidden="true" />Previous</button>
    <span>Page {page}</span>
    <button className="secondary" disabled={!hasNext} onClick={() => change(page + 1)}>Next<ChevronRight size={15} aria-hidden="true" /></button>
  </nav>
}

export function ListFeedback({ title, description, retry, loading }: {
  title: string; description?: string; retry?: () => void; loading?: boolean
}) {
  return <div className="work-list-feedback" role={retry ? 'alert' : 'status'}>
    <strong>{title}</strong>{description && <p>{description}</p>}
    {loading && <div className="work-skeleton" aria-hidden="true"><i /><i /><i /></div>}
    {retry && <button className="secondary" onClick={retry}>Try again</button>}
  </div>
}

export function Toast({ message, onDismiss }: { message: string; onDismiss: () => void }) {
  useEffect(() => {
    if (!message) return
    const timer = window.setTimeout(onDismiss, 6000)
    return () => window.clearTimeout(timer)
  }, [message, onDismiss])
  return <div className={message ? 'work-toast' : undefined}>
    <span aria-live="polite">{message && <><Check size={16} aria-hidden="true" />{message}</>}</span>
    {message && <button className="icon-button" aria-label="Dismiss notification" onClick={onDismiss}><X size={16} aria-hidden="true" /></button>}
  </div>
}

export function Dialog({ title, children, onClose, locked = false, closeWarning, drawer = false }: {
  title: string; children: ReactNode; onClose: () => void; locked?: boolean; closeWarning?: string; drawer?: boolean
}) {
  const ref = useRef<HTMLDialogElement>(null)
  const titleId = useId()
  useEffect(() => {
    const dialog = ref.current!
    const trigger = document.activeElement
    dialog.showModal()
    return () => {
      dialog.close()
      if (trigger instanceof HTMLElement && trigger.isConnected) trigger.focus()
    }
  }, [])
  function close() {
    if (!locked && (!closeWarning || window.confirm(closeWarning))) onClose()
  }
  return <dialog ref={ref} className={drawer ? 'work-dialog work-drawer' : 'work-dialog'} aria-labelledby={titleId}
    onCancel={event => { event.preventDefault(); close() }}>
    <header><h2 id={titleId}>{title}</h2>
      <button className="icon-button" aria-label="Close dialog" disabled={locked} onClick={close}><X size={19} aria-hidden="true" /></button>
    </header>
    <div className="work-dialog-body">{children}</div>
  </dialog>
}

export function RowActions({ label, children }: { label: string; children: ReactNode }) {
  const popover = useRef<HTMLDetailsElement>(null)
  useEffect(() => {
    function dismiss(event: PointerEvent) {
      const details = popover.current
      if (details?.open && event.target instanceof Node && !details.contains(event.target)) details.open = false
    }
    document.addEventListener('pointerdown', dismiss)
    return () => document.removeEventListener('pointerdown', dismiss)
  }, [])
  return <details ref={popover} className="work-row-actions" onKeyDown={event => {
    if (event.key !== 'Escape' || !event.currentTarget.open) return
    event.preventDefault()
    event.currentTarget.open = false
    event.currentTarget.querySelector('summary')?.focus()
  }}>
    <summary className="icon-button" aria-label={label}><MoreHorizontal size={18} aria-hidden="true" /></summary>
    <div onClick={event => {
      if (event.target instanceof Element && event.target.closest('button, a')) {
        const details = popover.current
        if (details) {
          details.open = false
          details.querySelector('summary')?.focus()
        }
      }
    }}>{children}</div>
  </details>
}

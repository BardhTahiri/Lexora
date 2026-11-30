import { useEffect, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, ApiError, type ClientDetails, type Matter, type OpenMatterInput } from '../api'
import { Dialog, ListFeedback, Pagination, SearchField } from '../components/WorkspaceUI'

type Props = { client?: ClientDetails; matter?: Matter; onCancel: () => void; onExpired: () => void; onSaved?: () => void }

export function OpenMatter({ client, matter, onCancel, onExpired, onSaved }: Props) {
  const cache = useQueryClient()
  const [selectedClient, setSelectedClient] = useState(client)
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const [dirty, setDirty] = useState(false)
  const [validationError, setValidationError] = useState('')
  const clients = useQuery({
    queryKey: ['clients', search, page],
    queryFn: ({ signal }) => api.clients(search, page, signal),
    enabled: !matter && !selectedClient,
  })
  const save = useMutation({
    mutationFn: async (input: OpenMatterInput & Pick<Matter, 'status'>) => {
      if (matter) return api.editMatter(matter.id, input)
      return api.openMatter(selectedClient!.id, input)
    },
    onSuccess: async id => {
      setDirty(false)
      await Promise.all(['dashboard', 'matters'].map(key => cache.invalidateQueries({ queryKey: [key] })))
      onCancel()
      onSaved?.()
      if (id) window.location.hash = 'matter/' + id
    },
    onError: error => { if (error instanceof ApiError && error.status === 401) onExpired() },
  })
  useEffect(() => {
    if (!dirty) return
    function warn(event: BeforeUnloadEvent) { event.preventDefault(); event.returnValue = '' }
    window.addEventListener('beforeunload', warn)
    return () => window.removeEventListener('beforeunload', warn)
  }, [dirty])
  const warning = dirty ? 'Discard unsaved matter changes?' : undefined
  const today = new Date().toISOString().slice(0, 10)
  return <Dialog title={matter ? 'Edit matter' : 'New matter'} onClose={onCancel} locked={save.isPending} closeWarning={warning}>
    {!matter && !selectedClient ? <div className="work-client-picker">
      <p>Choose the client for this matter.</p>
      <SearchField label="Find a client" value={search} onChange={value => { setSearch(value); setPage(1) }} />
      {clients.isPending ? <ListFeedback title="Loading clients…" loading /> : clients.isError
        ? <ListFeedback title="Couldn’t load clients." retry={() => void clients.refetch()} />
        : clients.data.length === 0 ? <ListFeedback title="No matching clients." description="Try another name or add a client from the directory." />
        : <ul>{clients.data.map(row => <li key={row.id}>
          <button className="secondary" type="button" onClick={() => setSelectedClient(row)}>{row.name}</button>
        </li>)}</ul>}
      {(page > 1 || clients.data?.length === 25) &&
        <Pagination label="Client selection pages" page={page} hasNext={clients.data?.length === 25} change={setPage} />}
    </div> : <form className="work-form" onInput={() => { setDirty(true); setValidationError('') }} onSubmit={event => {
      event.preventDefault()
      const form = new FormData(event.currentTarget)
      const field = (name: string) => String(form.get(name) ?? '').trim()
      for (const [name, label] of [['title', 'a title'], ['practice', 'a practice area'], ['summary', 'a summary']]) {
        if (field(name)) continue
        setValidationError('Enter ' + label + '.')
        const control = event.currentTarget.elements.namedItem(name)
        if (control instanceof HTMLElement) control.focus()
        return
      }
      save.mutate({
        title: field('title'), practice: field('practice'), summary: field('summary'),
        status: (field('status') || 'open') as Matter['status'],
        priority: field('priority') === 'high' ? 'high' : 'normal', deadline: field('deadline') || null,
      })
    }}>
      <p className="work-form-client"><span>Client</span><strong>{matter?.client ?? selectedClient?.name}</strong>
        {!client && !matter && <button type="button" className="secondary" disabled={save.isPending}
          onClick={() => { if (!warning || window.confirm(warning)) { setDirty(false); setSelectedClient(undefined) } }}>Change</button>}
      </p>
      <fieldset disabled={save.isPending} className="work-form-grid">
        <label className="full">Title<input name="title" autoComplete="off" required maxLength={160} defaultValue={matter?.title} /></label>
        <label className="full">Practice area<input name="practice" autoComplete="off" required maxLength={64} defaultValue={matter?.practice} /></label>
        <label className="full">Summary<textarea name="summary" autoComplete="off" required maxLength={1000} rows={4} defaultValue={matter?.summary} /></label>
        {matter && <label>Status<select name="status" defaultValue={matter.status}>
          <option value="open">Open</option><option value="inReview">In review</option><option value="closed">Closed</option>
        </select></label>}
        <label>Priority<select name="priority" defaultValue={matter?.priority}><option value="normal">Normal</option><option value="high">High</option></select></label>
        <label>Deadline (optional)<input name="deadline" type="date" min={matter?.openedAt.slice(0, 10) ?? today} defaultValue={matter?.deadline ?? ''} /></label>
      </fieldset>
      {validationError && <p role="alert">{validationError}</p>}
      {save.isError && <p role="alert">{save.error instanceof ApiError && save.error.status === 400
        ? 'Check the required fields and choose a deadline on or after the opening date.'
        : 'Couldn’t save the matter. Please try again.'}</p>}
      <div className="work-form-actions">
        <button className="secondary" type="button" disabled={save.isPending} onClick={() => {
          if (!warning || window.confirm(warning)) onCancel()
        }}>Cancel</button>
        <button className="primary" disabled={save.isPending}>{save.isPending ? 'Saving…' : matter ? 'Save changes' : 'Open matter'}</button>
      </div>
    </form>}
  </Dialog>
}

import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api, ApiError, type ClientDetails, type Matter, type OpenMatterInput } from '../api'

type Props = ({ client: ClientDetails; matter?: never } | { matter: Matter; client?: never }) &
  { onCancel: () => void; onExpired: () => void }

export function OpenMatter({ client, matter, onCancel, onExpired }: Props) {
  const cache = useQueryClient()
  const save = useMutation({
    mutationFn: async (input: OpenMatterInput & Pick<Matter, 'status'>) => {
      if (matter) await api.editMatter(matter.id, input)
      else await api.openMatter(client.id, input)
    },
    onSuccess: async () => {
      await Promise.all(['dashboard', 'matters'].map(key => cache.invalidateQueries({ queryKey: [key] })))
      if (matter) onCancel()
      else window.location.hash = 'overview'
    },
    onError: error => { if (error instanceof ApiError && error.status === 401) onExpired() },
  })
  const today = new Date().toISOString().slice(0, 10)
  return <section className="clients">
    <h1>{matter ? 'Edit matter' : 'Open matter'}</h1>
    <form className="panel matter-form" onSubmit={event => {
      event.preventDefault()
      const form = new FormData(event.currentTarget)
      const field = (name: string) => String(form.get(name) ?? '').trim()
      save.mutate({ title: field('title'), practice: field('practice'), summary: field('summary'),
        status: (field('status') || 'open') as Matter['status'],
        priority: field('priority') === 'high' ? 'high' : 'normal', deadline: field('deadline') || null })
    }}>
      <h2>{matter ? matter.client : client.name}</h2>
      <fieldset disabled={save.isPending}>
        <label>Title<input name="title" required maxLength={160} defaultValue={matter?.title} /></label>
        <label>Practice area<input name="practice" required maxLength={64} defaultValue={matter?.practice} /></label>
        <label>Summary<textarea name="summary" required maxLength={1000} rows={3} defaultValue={matter?.summary} /></label>
        {matter && <label>Status<select name="status" defaultValue={matter.status}>
          <option value="open">Open</option><option value="inReview">In review</option><option value="closed">Closed</option>
        </select></label>}
        <label>Priority<select name="priority" defaultValue={matter?.priority}><option value="normal">Normal</option><option value="high">High</option></select></label>
        <label>Deadline (optional)<input name="deadline" type="date" min={matter?.openedAt.slice(0, 10) ?? today} defaultValue={matter?.deadline ?? ''} /></label>
        <button className="primary">{save.isPending ? 'Saving…' : matter ? 'Save changes' : 'Open matter'}</button>
        <button className="secondary" type="button" onClick={onCancel}>Cancel</button>
      </fieldset>
      {save.isError && <p role="alert">{save.error instanceof ApiError && save.error.status === 400
        ? 'Check the required fields and choose a deadline on or after the opening date.'
        : 'Couldn’t save the matter. Please try again.'}</p>}
    </form>
  </section>
}

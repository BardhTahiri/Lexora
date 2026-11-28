import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api, ApiError, type ClientDetails, type OpenMatterInput } from '../api'

export function OpenMatter({ client, onCancel, onExpired }: {
  client: ClientDetails; onCancel: () => void; onExpired: () => void
}) {
  const cache = useQueryClient()
  const save = useMutation({
    mutationFn: (input: OpenMatterInput) => api.openMatter(client.id, input),
    onSuccess: async () => {
      await cache.invalidateQueries({ queryKey: ['dashboard'] })
      window.location.hash = 'overview'
    },
    onError: error => { if (error instanceof ApiError && error.status === 401) onExpired() },
  })
  const today = new Date().toISOString().slice(0, 10)
  return <section className="clients">
    <h1>Open matter</h1>
    <form className="panel matter-form" onSubmit={event => {
      event.preventDefault()
      const form = new FormData(event.currentTarget)
      const field = (name: string) => String(form.get(name) ?? '').trim()
      save.mutate({ title: field('title'), practice: field('practice'), summary: field('summary'),
        priority: field('priority') === 'high' ? 'high' : 'normal', deadline: field('deadline') || null })
    }}>
      <h2>{client.name}</h2>
      <fieldset disabled={save.isPending}>
        <label>Title<input name="title" required maxLength={160} /></label>
        <label>Practice area<input name="practice" required maxLength={64} /></label>
        <label>Summary<textarea name="summary" required maxLength={1000} rows={3} /></label>
        <label>Priority<select name="priority"><option value="normal">Normal</option><option value="high">High</option></select></label>
        <label>Deadline (optional)<input name="deadline" type="date" min={today} /></label>
        <button className="primary">{save.isPending ? 'Opening…' : 'Open matter'}</button>
        <button className="secondary" type="button" onClick={onCancel}>Cancel</button>
      </fieldset>
      {save.isError && <p role="alert">{save.error instanceof ApiError && save.error.status === 400
        ? 'Check the required fields and choose a deadline on or after today.'
        : 'Couldn’t open the matter. Please try again.'}</p>}
    </form>
  </section>
}

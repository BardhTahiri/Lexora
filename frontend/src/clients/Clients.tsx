import { useRef, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, ApiError, type ClientDetails } from '../api'
import { Feedback } from '../components/Feedback'
import { OpenMatter } from '../matters/OpenMatter'

export function Clients({ onExpired }: { onExpired: () => void }) {
  const cache = useQueryClient()
  const input = useRef<HTMLInputElement>(null)
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const [editing, setEditing] = useState<ClientDetails | null>(null)
  const [name, setName] = useState('')
  const [message, setMessage] = useState('')
  const [matterClient, setMatterClient] = useState<ClientDetails | null>(null)
  const clients = useQuery({ queryKey: ['clients', search, page],
    queryFn: ({ signal }) => api.clients(search, page, signal) })
  const save = useMutation({
    mutationFn: async () => {
      if (editing) await api.renameClient(editing.id, name.trim())
      else await api.createClient(name.trim())
    },
    onSuccess: async () => {
      setMessage(editing ? 'Client name updated.' : 'Client added.')
      setEditing(null)
      setName('')
      await Promise.all(['clients', 'dashboard', 'matters'].map(key => cache.invalidateQueries({ queryKey: [key] })))
    },
    onError: error => { if (error instanceof ApiError && error.status === 401) onExpired() },
  })
  function select(client: ClientDetails | null) {
    save.reset()
    setMessage('')
    setEditing(client)
    setName(client?.name ?? '')
    input.current?.focus()
  }
  if (matterClient) return <OpenMatter client={matterClient} onCancel={() => setMatterClient(null)} onExpired={onExpired} />
  return <section className="clients">
    <h1>Clients</h1>
    <form className="panel" onSubmit={event => { event.preventDefault(); if (name.trim()) save.mutate() }}>
      <h2>{editing ? 'Edit client' : 'Add client'}</h2>
      <label htmlFor="client-name">Client name</label>
      <input id="client-name" ref={input} required maxLength={160} value={name} disabled={save.isPending}
        onChange={e => { setName(e.target.value); setMessage('') }} />
      <button className="primary" disabled={save.isPending || !name.trim()}>{save.isPending ? 'Saving…' : editing ? 'Save changes' : 'Add client'}</button>
      {editing && <button type="button" className="secondary" disabled={save.isPending} onClick={() => select(null)}>Cancel</button>}
      {save.isError && <p role="alert">Couldn’t save the client. Check the name and try again.</p>}
      <span role="status">{message}</span>
    </form>
    <section className="panel" aria-label="Client directory">
      <label htmlFor="client-search">Search clients</label>
      <input id="client-search" type="search" value={search} maxLength={160}
        onChange={e => { setSearch(e.target.value); setPage(1) }} />
      {clients.isPending ? <Feedback message="Loading clients…" /> : clients.isError
        ? <Feedback message="Couldn’t load clients." retry={() => void clients.refetch()} />
        : clients.data.length ? <ul>{clients.data.map(client => <li key={client.id}>
          <span>{client.name}</span><button className="secondary" aria-label={'Edit ' + client.name}
            disabled={save.isPending} onClick={() => select(client)}>Edit</button>
          <button className="secondary" disabled={save.isPending} aria-label={'Open matter for ' + client.name}
            onClick={() => setMatterClient(client)}>Open matter</button></li>)}</ul>
        : <p>{search ? 'No matching clients.' : 'No clients on this page.'}</p>}
      {(page > 1 || clients.data?.length === 25) && <nav aria-label="Client pages">
        <button className="secondary" disabled={page === 1} onClick={() => setPage(page - 1)}>Previous</button>
        <span>Page {page}</span>
        <button className="secondary" disabled={clients.data?.length !== 25} onClick={() => setPage(page + 1)}>Next</button>
      </nav>}
    </section>
  </section>
}

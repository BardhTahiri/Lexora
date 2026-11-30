import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { FolderPlus, Pencil, Plus } from 'lucide-react'
import { api, ApiError, type ClientDetails } from '../api'
import { Dialog, ListFeedback, PageHeader, Pagination, SearchField, Table, Toast } from '../components/WorkspaceUI'
import { OpenMatter } from '../matters/OpenMatter'

export function Clients({ onExpired }: { onExpired: () => void }) {
  const cache = useQueryClient()
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const [editor, setEditor] = useState<{ client?: ClientDetails } | null>(null)
  const [name, setName] = useState('')
  const [message, setMessage] = useState('')
  const [matterClient, setMatterClient] = useState<ClientDetails | null>(null)
  const clients = useQuery({
    queryKey: ['clients', search, page],
    queryFn: ({ signal }) => api.clients(search, page, signal),
  })
  const save = useMutation({
    mutationFn: async () => {
      if (editor?.client) await api.renameClient(editor.client.id, name.trim())
      else await api.createClient(name.trim())
    },
    onSuccess: async () => {
      setMessage(editor?.client ? 'Client name updated.' : 'Client added.')
      setEditor(null)
      await Promise.all(['clients', 'dashboard', 'matters'].map(key => cache.invalidateQueries({ queryKey: [key] })))
    },
    onError: error => { if (error instanceof ApiError && error.status === 401) onExpired() },
  })
  function openEditor(client?: ClientDetails) {
    save.reset()
    setEditor({ client })
    setName(client?.name ?? '')
  }
  const warning = name !== (editor?.client?.name ?? '') ? 'Discard unsaved client changes?' : undefined
  return <section className="work-page">
    <PageHeader title="Clients" description="Manage client records and open matters for them."
      actions={<button className="primary" onClick={() => openEditor()}><Plus size={16} aria-hidden="true" />New client</button>} />
    <section className="work-data-region" aria-label="Client directory">
      <div className="work-toolbar">
        <SearchField label="Search clients" value={search} onChange={value => { setSearch(value); setPage(1) }} />
        {search && <button className="secondary" onClick={() => { setSearch(''); setPage(1) }}>Clear search</button>}
      </div>
      {clients.isPending ? <ListFeedback title="Loading clients…" loading /> : clients.isError
        ? <ListFeedback title="Couldn’t load clients." retry={() => void clients.refetch()} />
        : clients.data.length ? <Table label="Client directory" columns={['Client name', 'Actions']}>
          {clients.data.map(client => <tr key={client.id}>
            <td><div className="work-client-name"><span className="work-initials" aria-hidden="true">
              {client.name.match(/[\p{L}\p{N}]+/gu)?.slice(0, 2).map(word => [...word][0]).join('').toUpperCase() || '•'}
            </span><strong>{client.name}</strong></div></td>
            <td><div className="work-row-buttons">
              <button className="icon-button" aria-label={'Edit ' + client.name} title="Edit client" onClick={() => openEditor(client)}><Pencil size={16} aria-hidden="true" /></button>
              <button className="secondary" aria-label={'Create matter for ' + client.name} onClick={() => setMatterClient(client)}>
                <FolderPlus size={16} aria-hidden="true" />Create matter
              </button>
            </div></td>
          </tr>)}
        </Table> : <ListFeedback title={search ? 'No matching clients.' : 'No clients on this page.'}
          description={search ? 'Try a different name or clear the search.' : 'Add a client to begin organizing their matters.'} />}
      {(page > 1 || clients.data?.length === 25) && <Pagination label="Client pages" page={page}
        hasNext={clients.data?.length === 25} change={setPage} />}
    </section>
    {editor && <Dialog title={editor.client ? 'Edit client' : 'New client'} onClose={() => setEditor(null)}
      locked={save.isPending} closeWarning={warning}>
      <form className="work-form" onSubmit={event => { event.preventDefault(); if (name.trim()) save.mutate() }}>
        <label>Client name<input name="clientName" autoComplete="organization" required maxLength={160} value={name}
          disabled={save.isPending} aria-invalid={save.isError || undefined}
          aria-describedby={save.isError ? 'client-save-error' : undefined} onChange={event => setName(event.target.value)} /></label>
        {save.isError && <p id="client-save-error" role="alert">Couldn’t save the client. Check the name and try again.</p>}
        <div className="work-form-actions">
          <button type="button" className="secondary" disabled={save.isPending} onClick={() => {
            if (!warning || window.confirm(warning)) setEditor(null)
          }}>Cancel</button>
          <button className="primary" disabled={save.isPending || !name.trim()}>
            {save.isPending ? 'Saving…' : editor.client ? 'Save changes' : 'Add client'}
          </button>
        </div>
      </form>
    </Dialog>}
    {matterClient && <OpenMatter client={matterClient} onCancel={() => setMatterClient(null)} onExpired={onExpired} />}
    <Toast message={message} onDismiss={() => setMessage('')} />
  </section>
}

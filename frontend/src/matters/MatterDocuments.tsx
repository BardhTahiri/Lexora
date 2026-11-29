import { useEffect, useRef, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, ApiError } from '../api'
import { DocumentVersions } from './DocumentVersions'
import { SignatureRequests } from './SignatureRequests'

export function MatterDocuments({ matterId }: { matterId: string }) {
  const [page, setPage] = useState(1)
  const [requestTarget, setRequestTarget] = useState<{ id: string; label: string } | null>(null)
  const [historyId, setHistoryId] = useState<string | null>(null)
  const [editing, setEditing] = useState<string | null>(null)
  const [name, setName] = useState('')
  const [search, setSearch] = useState('')
  const [message, setMessage] = useState('')
  const form = useRef<HTMLFormElement>(null)
  const cache = useQueryClient()
  const rename = useMutation({ mutationFn: (id: string) => api.renameDocument(matterId, id, name), onSuccess: async () => {
    setEditing(null); setMessage('Document renamed.'); await cache.invalidateQueries({ queryKey: ['documents', matterId] })
  } })
  const query = useQuery({ queryKey: ['documents', matterId, page, search], queryFn: ({ signal }) => api.documents(matterId, page, search, signal) })
  const upload = useMutation({ mutationFn: (file: File) => api.uploadDocument(matterId, file),
    onSuccess: async () => { form.current?.reset(); setPage(1); setSearch(''); setMessage('PDF uploaded.'); await cache.invalidateQueries({ queryKey: ['documents', matterId] }) } })
  const error = upload.error ?? query.error
  useEffect(() => {
    if (error instanceof ApiError && error.status === 401) void cache.invalidateQueries({ queryKey: ['session'] })
  }, [error, cache])
  return <section className="matter-notes matter-documents" aria-labelledby="documents-title">
    <h3 id="documents-title">Documents</h3>
    <p>PDF only, up to 5 MiB and 200 pages. Password-protected files are not supported.</p>
    <form ref={form} onSubmit={event => {
      event.preventDefault(); setMessage('')
      const file = new FormData(event.currentTarget).get('file')
      if (!(file instanceof File) || file.size === 0 || file.size > 5242880) { setMessage('Choose a PDF between 1 byte and 5 MiB.'); return }
      upload.mutate(file)
    }}>
      <label>PDF file<input name="file" type="file" accept=".pdf,application/pdf" required disabled={upload.isPending} /></label>
      <button className="primary" disabled={upload.isPending}>{upload.isPending ? 'Uploading…' : 'Upload PDF'}</button>
    </form>
    {message && <p role="status">{message}</p>}
    {requestTarget && <><button className="secondary" onClick={() => setRequestTarget(null)}>Close signature requests</button><SignatureRequests key={requestTarget.id} matterId={matterId} documentId={requestTarget.id} documentLabel={requestTarget.label} /></>}
    {historyId && <><button className="secondary" onClick={() => setHistoryId(null)}>Close version history</button><DocumentVersions key={historyId} matterId={matterId} documentId={historyId} /></>}
    <label>Search documents<input type="search" maxLength={160} value={search} placeholder="Filename" onChange={event => { setSearch(event.target.value); setPage(1) }} /></label>
    {search && <button className="secondary" onClick={() => { setSearch(''); setPage(1) }}>Clear document search</button>}
    {error && <p role="alert">{error instanceof ApiError && [400, 413].includes(error.status) ? 'Check the file: it must be a valid unencrypted PDF within the limits above.' : 'Could not access documents. The matter may be archived, or the connection failed.'}</p>}
    {query.isPending ? <p>Loading documents…</p> : query.isError ? <button className="secondary" onClick={() => void query.refetch()}>Retry documents</button> : <>
      {query.data.items.length === 0 ? <p>{search.trim() ? 'No matching documents.' : 'No documents on this page.'}</p> : <ul className="note-list">{query.data.items.map(d => <li key={d.id}>
        <div><strong>{d.name}</strong><p>Version {d.version} · {Math.ceil(d.size / 1024)} KiB</p></div>
        <button className="secondary" onClick={() => setHistoryId(d.id)}>Versions of {d.name}</button>
        <button className="secondary" onClick={() => setRequestTarget({ id: d.id, label: `Version ${d.version}: ${d.name}` })}>Signature requests for {d.name}</button>
        {editing === d.id ? <form onSubmit={event => { event.preventDefault(); rename.mutate(d.id) }}>
          <label>Document filename<input autoFocus required minLength={5} maxLength={160} value={name} disabled={rename.isPending} onChange={event => setName(event.target.value)} /></label>
          <p>Keep the .pdf extension. Do not include folder paths.</p>
          <button className="primary" disabled={rename.isPending}>{rename.isPending ? 'Saving…' : 'Save filename'}</button>
          <button type="button" className="secondary" disabled={rename.isPending} onClick={() => { setEditing(null); rename.reset() }}>Cancel rename</button>
          {rename.isError && <p role="alert">Could not rename. Check the filename and retry.</p>}
        </form> : <button className="secondary" onClick={() => { rename.reset(); setEditing(d.id); setName(d.name) }}>Rename {d.name}</button>}
        <div><a aria-label={`Preview ${d.name} (opens new tab)`} href={`/api/matters/${matterId}/documents/${d.id}`} target="_blank" rel="noopener noreferrer">Preview ↗</a>{' · '}
          <a aria-label={`Download ${d.name}`} href={`/api/matters/${matterId}/documents/${d.id}?download=true`}>Download</a></div>
      </li>)}</ul>}
      {(page > 1 || query.data.hasNext) && <nav className="task-pages" aria-label="Document pages">
        <button className="secondary" disabled={page === 1} onClick={() => setPage(page - 1)}>Previous documents</button>
        <span>Page {page}</span><button className="secondary" disabled={!query.data.hasNext} onClick={() => setPage(page + 1)}>Next documents</button>
      </nav>}
    </>}
  </section>
}

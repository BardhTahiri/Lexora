import { useEffect, useRef, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, ApiError } from '../api'
import { SignatureRequests } from './SignatureRequests'

export function DocumentVersions({ matterId, documentId }: { matterId: string; documentId: string }) {
  const [page, setPage] = useState(1)
  const [requestTarget, setRequestTarget] = useState<{ id: string; label: string } | null>(null)
  const [message, setMessage] = useState('')
  const form = useRef<HTMLFormElement>(null)
  const cache = useQueryClient()
  const history = useQuery({ queryKey: ['documents', matterId, 'history', documentId, page], queryFn: ({ signal }) => api.documentHistory(matterId, documentId, page, signal) })
  const upload = useMutation({ mutationFn: (file: File) => api.uploadDocument(matterId, file, documentId), onSuccess: async () => {
    form.current?.reset(); setPage(1); setMessage('New version saved. Previous PDFs are preserved.')
    await cache.invalidateQueries({ queryKey: ['documents', matterId] })
  } })
  const error = upload.error ?? history.error
  useEffect(() => { if (error instanceof ApiError && error.status === 401) void cache.invalidateQueries({ queryKey: ['session'] }) }, [error, cache])
  return <div aria-label="Document versions" role="region">
    <h4>Version history</h4>
    {requestTarget && <><button onClick={() => setRequestTarget(null)}>Close version requests</button><SignatureRequests key={requestTarget.id} matterId={matterId} documentId={requestTarget.id} documentLabel={requestTarget.label} /></>}
    <form ref={form} onSubmit={event => {
      event.preventDefault(); setMessage('')
      const file = new FormData(event.currentTarget).get('file')
      if (!(file instanceof File) || !file.size || file.size > 5242880) { setMessage('Choose a PDF up to 5 MiB.'); return }
      upload.mutate(file)
    }}>
      <label>New version PDF<input type="file" name="file" accept=".pdf,application/pdf" required disabled={upload.isPending} /></label>
      <button className="primary" disabled={upload.isPending}>{upload.isPending ? 'Uploading…' : 'Upload new version'}</button>
    </form>
    {message && <p role="status">{message}</p>}
    {error && <p role="alert">Could not access versions. Check your connection and use a valid, unencrypted PDF up to 5 MiB and 200 pages.</p>}
    {history.isPending ? <p>Loading versions…</p> : history.isError ? <button onClick={() => void history.refetch()}>Retry versions</button> : <>
      <ol className="note-list">{history.data.items.map(v => <li key={v.id}>
        <strong>Version {v.version}: {v.name}</strong><p>{new Date(v.createdAt).toLocaleString()} · {Math.ceil(v.size / 1024)} KiB</p>
        <button className="secondary" onClick={() => setRequestTarget({ id: v.id, label: `Version ${v.version}: ${v.name}` })}>Signature requests for version {v.version}</button>
        <a href={`/api/matters/${matterId}/documents/${v.id}`} target="_blank" rel="noopener noreferrer">Preview version {v.version}</a>{' · '}
        <a href={`/api/matters/${matterId}/documents/${v.id}?download=true`}>Download version {v.version}</a>
      </li>)}</ol>
      {history.data.items.length === 0 && <p>No versions on this page.</p>}
      {(page > 1 || history.data.hasNext) && <nav aria-label="Version pages"><button disabled={page === 1} onClick={() => setPage(page - 1)}>Previous versions</button><button disabled={!history.data.hasNext} onClick={() => setPage(page + 1)}>Next versions</button></nav>}
    </>}
  </div>
}

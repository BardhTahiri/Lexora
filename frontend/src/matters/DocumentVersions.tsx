import { useEffect, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, ApiError, type DocumentDetails } from '../api'
import { Dialog, ListFeedback, Pagination } from '../components/WorkspaceUI'
import { formatDate } from '../format'
import { PdfUpload } from './PdfUpload'
import { SignatureRequests } from './SignatureRequests'

export function DocumentVersions({ matterId, documentId, signaturesOnly, onClose }: {
  matterId: string; documentId: string; signaturesOnly: boolean; onClose: () => void
}) {
  const [page, setPage] = useState(1)
  const [target, setTarget] = useState<DocumentDetails | null>(null)
  const [uploads, setUploads] = useState(0)
  const cache = useQueryClient()
  const history = useQuery({
    queryKey: ['documents', matterId, 'history', documentId, page],
    queryFn: ({ signal }) => api.documentHistory(matterId, documentId, page, signal),
  })
  const upload = useMutation({
    mutationFn: (file: File) => api.uploadDocument(matterId, file, documentId),
    onSuccess: async () => {
      setUploads(value => value + 1)
      setPage(1)
      await cache.invalidateQueries({ queryKey: ['documents', matterId] })
    },
  })
  const error = upload.error ?? history.error
  useEffect(() => {
    if (error instanceof ApiError && error.status === 401) void cache.invalidateQueries({ queryKey: ['session'] })
  }, [error, cache])

  return <Dialog title={signaturesOnly ? 'Choose a PDF version' : 'Version history'} onClose={onClose} drawer locked={upload.isPending}>
    <div aria-label="Document versions" role="region" className="work-version-content">
      {!signaturesOnly && <PdfUpload key={uploads} label="New version PDF" action="Upload new version" pending={upload.isPending} onUpload={upload.mutate} />}
      {uploads > 0 && <p role="status">New version saved. Previous PDFs are preserved.</p>}
      {upload.isError && <p role="alert">Could not upload a new version. Use an unencrypted PDF up to 5 MiB and 200 pages.</p>}
      {history.isPending ? <ListFeedback title="Loading versions…" loading /> : history.isError
        ? <ListFeedback title="Couldn’t load versions." retry={() => void history.refetch()} />
        : history.data.items.length === 0 ? <ListFeedback title="No versions on this page." /> : <ol className="work-version-list">
          {history.data.items.map(version => {
            const path = `/api/matters/${matterId}/documents/${version.id}`
            return <li key={version.id}>
              <span className="work-file-tag">Version {version.version}</span>
              <strong>{version.name}</strong>
              <p className="work-muted">{formatDate(version.createdAt, { dateStyle: 'medium' })} · {Math.ceil(version.size / 1024)} KiB</p>
              <div className="work-row-buttons">
                <a className="secondary" href={path} target="_blank" rel="noopener noreferrer" aria-label={`Preview version ${version.version} (opens new tab)`}>Preview version {version.version}</a>
                <a className="secondary" href={path + '?download=true'}>Download version {version.version}</a>
                <button className="secondary" aria-label={`Signature requests for version ${version.version}`}
                  aria-pressed={target?.id === version.id} onClick={() => setTarget(version)}>Signature requests</button>
              </div>
            </li>
          })}
        </ol>}
      {(page > 1 || history.data?.hasNext) && <Pagination label="Version pages" page={page} hasNext={history.data?.hasNext === true} change={setPage} />}
      {target && <section className="work-signature-panel" aria-label="Selected PDF version">
        <button className="secondary" onClick={() => setTarget(null)}>Close version requests</button>
        <SignatureRequests key={target.id} matterId={matterId} documentId={target.id} documentLabel={`Version ${target.version}: ${target.name}`} />
      </section>}
    </div>
  </Dialog>
}

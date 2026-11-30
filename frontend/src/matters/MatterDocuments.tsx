import { useEffect, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Download, ExternalLink, FileText, History, PenLine, Pencil } from 'lucide-react'
import { api, ApiError, type DocumentDetails } from '../api'
import { Dialog, ListFeedback, Pagination, RowActions, SearchField } from '../components/WorkspaceUI'
import { formatDate } from '../format'
import { DocumentVersions } from './DocumentVersions'
import { PdfUpload } from './PdfUpload'

export function MatterDocuments({ matterId, signaturesOnly = false }: { matterId: string; signaturesOnly?: boolean }) {
  const [page, setPage] = useState(1)
  const [history, setHistory] = useState<DocumentDetails | null>(null)
  const [editing, setEditing] = useState<DocumentDetails | null>(null)
  const [name, setName] = useState('')
  const [search, setSearch] = useState('')
  const [message, setMessage] = useState('')
  const [uploadKey, setUploadKey] = useState(0)
  const cache = useQueryClient()
  const refresh = () => cache.invalidateQueries({ queryKey: ['documents', matterId] })
  const rename = useMutation({
    mutationFn: (id: string) => api.renameDocument(matterId, id, name),
    onSuccess: async () => { setEditing(null); setMessage('Document renamed.'); await refresh() },
  })
  const query = useQuery({
    queryKey: ['documents', matterId, page, search],
    queryFn: ({ signal }) => api.documents(matterId, page, search, signal),
  })
  const upload = useMutation({
    mutationFn: (file: File) => api.uploadDocument(matterId, file),
    onSuccess: async () => {
      setUploadKey(key => key + 1)
      setPage(1)
      setSearch('')
      setMessage('PDF uploaded.')
      await refresh()
    },
  })
  const error = upload.error ?? query.error ?? rename.error
  useEffect(() => {
    if (error instanceof ApiError && error.status === 401) void cache.invalidateQueries({ queryKey: ['session'] })
  }, [error, cache])
  const title = signaturesOnly ? 'Signatures' : 'Documents'
  return <section className="work-feature" aria-labelledby="documents-title">
    <header className="work-feature-head"><h2 id="documents-title">{title}</h2>
      <p>{signaturesOnly ? 'Choose a PDF version to sign as Admin, invite a client or check its signing status.' : 'Manage the PDFs and version history for this matter.'}</p>
    </header>
    {!signaturesOnly && <PdfUpload key={uploadKey} label="PDF file" action="Upload PDF" pending={upload.isPending}
      onUpload={file => { setMessage(''); upload.mutate(file) }} />}
    {message && <p className="work-inline-status" role="status">{message}</p>}
    {upload.isError && <p role="alert">{upload.error instanceof ApiError && [400, 413].includes(upload.error.status)
      ? 'Check the file: it must be a valid unencrypted PDF within the limits above.'
      : 'Could not upload the PDF. Check the connection and try again.'}</p>}
    <div className="work-data-region">
      <div className="work-toolbar">
        <SearchField label="Search documents" value={search} onChange={value => { setSearch(value); setPage(1) }} />
        {search && <button className="secondary" onClick={() => { setSearch(''); setPage(1) }}>Clear document search</button>}
      </div>
      {query.isPending ? <ListFeedback title="Loading documents…" loading /> : query.isError
        ? <ListFeedback title="Could not access documents." description="The matter may be archived, or the connection failed." retry={() => void query.refetch()} />
        : query.data.items.length === 0
          ? <ListFeedback title={search.trim() ? 'No matching documents.' : 'No documents on this page.'}
            description={search.trim() ? 'Try another filename.' : 'Upload a PDF in Documents to get started.'} />
          : <ul className="work-file-list">
            {query.data.items.map(document => {
              const path = `/api/matters/${matterId}/documents/${document.id}`
              return <li key={document.id}>
                <span className="work-file-icon"><FileText size={20} aria-hidden="true" /></span>
                <div className="work-file-info"><strong>{document.name}</strong>
                  <p><span className="work-file-tag">PDF</span><span>Version {document.version}</span>
                    <span>{Math.ceil(document.size / 1024)} KiB</span>
                    <time dateTime={document.createdAt}>{formatDate(document.createdAt, { dateStyle: 'medium' })}</time>
                  </p>
                </div>
                <div className="work-row-buttons">
                  {signaturesOnly ? <button className="secondary" onClick={() => setHistory(document)}><PenLine size={16} aria-hidden="true" />Choose version</button> : <>
                    <a className="icon-button" aria-label={`Preview ${document.name} (opens new tab)`} title="Preview PDF"
                      href={path} target="_blank" rel="noopener noreferrer"><ExternalLink size={17} aria-hidden="true" /></a>
                    <a className="icon-button" aria-label={`Download ${document.name}`} title="Download PDF"
                      href={path + '?download=true'}><Download size={17} aria-hidden="true" /></a>
                    <RowActions label={`Actions for ${document.name}`}>
                      <button aria-label={`Versions of ${document.name}`} onClick={() => setHistory(document)}><History size={16} aria-hidden="true" />Version history</button>
                      <button aria-label={`Rename ${document.name}`} onClick={() => { rename.reset(); setEditing(document); setName(document.name) }}>
                        <Pencil size={16} aria-hidden="true" />Rename PDF
                      </button>
                    </RowActions>
                  </>}
                </div>
              </li>
            })}
          </ul>}
      {(page > 1 || query.data?.hasNext) && <Pagination label="Document pages" page={page} hasNext={query.data?.hasNext === true} change={setPage} />}
    </div>
    {history && <DocumentVersions matterId={matterId} documentId={history.id} signaturesOnly={signaturesOnly} onClose={() => setHistory(null)} />}
    {editing && <Dialog title="Rename PDF" onClose={() => setEditing(null)} locked={rename.isPending}
      closeWarning={name !== editing.name ? 'Discard the new filename?' : undefined}>
      <form className="work-form" onSubmit={event => { event.preventDefault(); rename.mutate(editing.id) }}>
        <label>Document filename<input name="documentName" required minLength={5} maxLength={160} value={name}
          disabled={rename.isPending} aria-describedby="filename-help" onChange={event => setName(event.target.value)} /></label>
        <p id="filename-help" className="work-muted">Keep the .pdf extension. Do not include folder paths.</p>
        {rename.isError && <p role="alert">Could not rename. Check the filename and retry.</p>}
        <div className="work-form-actions">
          <button type="button" className="secondary" disabled={rename.isPending} onClick={() => setEditing(null)}>Cancel rename</button>
          <button className="primary" disabled={rename.isPending}>{rename.isPending ? 'Saving…' : 'Save filename'}</button>
        </div>
      </form>
    </Dialog>}
  </section>
}

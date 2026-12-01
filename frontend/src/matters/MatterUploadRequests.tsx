import { useEffect, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, ApiError, type UploadRequest } from '../api'
import { Dialog, ListFeedback, Pagination } from '../components/WorkspaceUI'
import { formatDate } from '../format'

export function MatterUploadRequests({ matterId }: { matterId: string }) {
  const [label, setLabel] = useState('')
  const [link, setLink] = useState('')
  const [copied, setCopied] = useState(false)
  const [page, setPage] = useState(1)
  const [target, setTarget] = useState<string | null>(null)
  const [submission, setSubmission] = useState<UploadRequest | null>(null)
  const [decision, setDecision] = useState<'accept' | 'correct'>('accept')
  const [instructions, setInstructions] = useState('')
  const [notice, setNotice] = useState('')
  const cache = useQueryClient()
  const key = ['upload-requests', matterId]
  const list = useQuery({ queryKey: [...key, page], queryFn: ({ signal }) => api.uploadRequests(matterId, page, signal) })
  const create = useMutation({
    gcTime: 0,
    mutationFn: () => api.createUploadRequest(matterId, label.trim()),
    onSuccess: ({ token }) => {
      setLink(new URL('/upload#' + token, window.location.origin).href)
      setLabel('')
      setPage(1)
      return cache.invalidateQueries({ queryKey: key })
    },
  })
  const revoke = useMutation({
    mutationFn: (id: string) => api.revokeUploadRequest(matterId, id),
    onSuccess: () => { setTarget(null); return cache.invalidateQueries({ queryKey: key }) },
  })
  const review = useMutation({
    gcTime: 0,
    mutationFn: (id: string) => api.reviewUploadRequest(matterId, id, decision, decision === 'correct' ? instructions.trim() : undefined),
    onSuccess: result => {
      setSubmission(null)
      setNotice(result ? 'Correction requested.' : 'Submission accepted.')
      if (result) {
        setLink(new URL('/upload#' + result.token, window.location.origin).href)
        setPage(1)
      }
      return cache.invalidateQueries({ queryKey: key })
    },
    onError: () => { void cache.invalidateQueries({ queryKey: key }) },
  })
  const error = create.error ?? revoke.error ?? review.error
  useEffect(() => { if (error instanceof ApiError && error.status === 401) void cache.invalidateQueries({ queryKey: ['session'] }) }, [error, cache])

  return <section className="work-feature" aria-labelledby="upload-requests-title">
    <header className="work-feature-head"><h2 id="upload-requests-title">Document requests</h2>
      <p>Give a client a private link to upload one PDF. Links expire after seven days.</p>
    </header>
    <form className="work-form" onSubmit={event => { event.preventDefault(); create.mutate() }}>
      <label>Document to request<input value={label} onChange={event => setLabel(event.target.value)} required maxLength={160} /></label>
      <div><button className="primary" disabled={create.isPending || !label.trim()}>{create.isPending ? 'Creating…' : 'Create upload link'}</button></div>
      {create.isError && <p role="alert">Couldn’t create the request. Check the matter and try again.</p>}
    </form>
    {notice && <p role="status">{notice}</p>}
    {link && <Dialog title="Share the upload link" onClose={() => { setLink(''); setCopied(false); create.reset(); review.reset() }}>
      <form className="work-form" onSubmit={event => event.preventDefault()}>
        <p>Send this link privately to the intended recipient. It is only shown here once.</p>
        <label>Private upload link<input readOnly value={link} onFocus={event => event.target.select()} /></label>
        <div><button type="button" className="secondary" onClick={() => {
          void navigator.clipboard?.writeText(link).then(() => setCopied(true)).catch(() => setCopied(false))
        }}>Copy link</button></div>
        <p role="status">{copied ? 'Link copied.' : 'You can also select and copy the link manually.'}</p>
      </form>
    </Dialog>}
    <div className="work-data-region work-request-list">
      {list.isPending ? <ListFeedback title="Loading requests…" loading />
        : list.isError ? <ListFeedback title="Couldn’t load requests." retry={() => void list.refetch()} />
        : !list.data.items.length ? <ListFeedback title="No document requests on this page." />
        : <ul className="work-file-list">{list.data.items.map(row => <li key={row.id}>
          <div className="work-file-info"><strong>{row.label}</strong>
            {row.correctsRequestId && <p>Correction request</p>}
            {row.correctionInstructions && <p className="work-correction-instructions">{row.correctionInstructions}</p>}
            {row.reviewedAt && <p>Reviewed {formatDate(row.reviewedAt, { dateStyle: 'medium', timeStyle: 'short' })} UTC</p>}
            <p>{row.status} · Expires {formatDate(row.expiresAt, { dateStyle: 'medium', timeStyle: 'short' })} UTC</p>
          </div>
          <div className="work-row-buttons">
            {row.documentId && <a className="secondary" target="_blank" rel="noopener noreferrer"
              href={`/api/matters/${matterId}/documents/${row.documentId}`}>Review PDF (opens new tab)</a>}
            {row.status === 'Awaiting upload' && <button className="secondary" onClick={() => { revoke.reset(); setTarget(row.id) }}>Revoke link</button>}
            {row.status === 'Submitted' && <button className="secondary" onClick={() => {
              review.reset(); setNotice(''); setDecision('accept'); setInstructions(''); setSubmission(row)
            }}>Record review</button>}
          </div>
        </li>)}</ul>}
      {(page > 1 || list.data?.hasNext) && <Pagination label="Request pages" page={page} hasNext={list.data?.hasNext === true} change={setPage} />}
    </div>
    {submission && <Dialog title="Review submission" onClose={() => setSubmission(null)} locked={review.isPending}>
      <form className="work-form" onSubmit={event => { event.preventDefault(); review.mutate(submission.id) }}>
        <p><strong>{submission.label}</strong></p>
        <a href={`/api/matters/${matterId}/documents/${submission.documentId}`} target="_blank" rel="noopener noreferrer">Open submitted PDF (opens new tab)</a>
        <label>Review decision<select value={decision} disabled={review.isPending} onChange={event => setDecision(event.target.value === 'correct' ? 'correct' : 'accept')}>
          <option value="accept">Accept submission</option>
          <option value="correct">Request a correction</option>
        </select></label>
        {decision === 'correct' && <label>Correction instructions<textarea required maxLength={1000} rows={4} value={instructions}
          disabled={review.isPending} onChange={event => setInstructions(event.target.value)} /></label>}
        {review.isError && <p role="alert">{review.error instanceof ApiError && review.error.status === 409
          ? 'This request no longer has a submission awaiting review. Close this dialog to see its status.'
          : 'Couldn’t record the review. Check the details and try again.'}</p>}
        <div className="work-form-actions">
          <button className="secondary" type="button" disabled={review.isPending} onClick={() => setSubmission(null)}>Cancel</button>
          <button className="primary" disabled={review.isPending || (decision === 'correct' && !instructions.trim())}>
            {review.isPending ? 'Saving…' : decision === 'correct' ? 'Create correction link' : 'Accept submission'}
          </button>
        </div>
      </form>
    </Dialog>}
    {target && <Dialog title="Revoke upload link?" onClose={() => setTarget(null)} locked={revoke.isPending}>
      <p>The recipient will no longer be able to submit through this link.</p>
      {revoke.isError && <p role="alert">Couldn’t revoke the link. Try again.</p>}
      <div className="work-form-actions"><button className="work-danger" disabled={revoke.isPending} onClick={() => revoke.mutate(target)}>
        {revoke.isPending ? 'Revoking…' : 'Confirm revoke'}
      </button></div>
    </Dialog>}
  </section>
}

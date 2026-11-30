import { useEffect, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, ApiError } from '../api'
import { Dialog } from '../components/WorkspaceUI'
import { formatDate } from '../format'

export function SignatureRequests({ matterId, documentId, documentLabel }: { matterId: string; documentId: string; documentLabel: string }) {
  const cache = useQueryClient()
  const [name, setName] = useState('')
  const [email, setEmail] = useState('')
  const [message, setMessage] = useState('')
  const [confirm, setConfirm] = useState<{ id: string; signer: string } | null>(null)
  const key = ['documents', matterId, 'signature-requests', documentId]
  const requests = useQuery({ queryKey: key, queryFn: ({ signal }) => api.signatureRequests(matterId, documentId, signal), refetchInterval: 30_000 })
  const create = useMutation({ mutationFn: () => api.createSignatureRequest(matterId, documentId, name, email), onSuccess: async () => {
    setName(''); setEmail(''); setMessage('Request prepared. Check its email status below.'); await cache.invalidateQueries({ queryKey: key })
  } })
  const revoke = useMutation({ mutationFn: (id: string) => api.revokeSignatureRequest(matterId, documentId, id), onSuccess: async () => {
    setConfirm(null); setMessage('Request revoked.'); await cache.invalidateQueries({ queryKey: key })
  } })
  const error = create.error ?? revoke.error ?? requests.error
  useEffect(() => { if (error instanceof ApiError && error.status === 401) void cache.invalidateQueries({ queryKey: ['session'] }) }, [error, cache])
  const pending = create.isPending || revoke.isPending
  const isActive = (status: string) => status !== 'Revoked' && status !== 'Expired' && status !== 'Signed'
  return <section aria-label="Signature requests" className="matter-notes">
    <h2>Signature requests</h2>
    <p><strong>{documentLabel}</strong></p>
    <p>Prepare one signer for this PDF version. Requests expire after 7 days. Prepared requests wait for the email worker. Sent means the mail server accepted the invitation.</p>
    <form className="work-signature-form" onSubmit={event => { event.preventDefault(); setMessage(''); revoke.reset(); create.mutate() }}>
      <label>Signer name<input name="signerName" autoComplete="off" required maxLength={120} value={name} disabled={pending} onChange={event => setName(event.target.value)} /></label>
      <label>Signer email<input name="signerEmail" type="email" autoComplete="off" spellCheck={false} required maxLength={254} value={email} disabled={pending} onChange={event => setEmail(event.target.value)} /></label>
      <button className="primary" disabled={pending || requests.isPending || requests.isError || requests.data?.some(r => isActive(r.status))}>{create.isPending ? 'Preparing…' : 'Prepare signature request'}</button>
    </form>
    {message && <p role="status">{message}</p>}
    {error && <p role="alert">{error instanceof ApiError && error.status === 409 ? 'This version already has an active request. Refresh the list before continuing.' : 'Could not update requests. Check the signer details and connection, then retry.'}</p>}
    {requests.isPending ? <p>Loading requests…</p> : requests.isError ? <button onClick={() => void requests.refetch()}>Retry requests</button> : <>
      {requests.data.length === 0 ? <p>No signature requests for this version.</p> : <ul className="note-list">{requests.data.map(r => <li key={r.id}>
        <strong>{r.signerName}</strong><p>{r.email}</p>
        <p><span className={'badge ' + (r.status === 'Signed' ? 'open' : isActive(r.status) ? 'inReview' : 'closed')}>{r.status}</span>{' · Expires '}<time dateTime={r.expiresAt}>{formatDate(r.expiresAt, { dateStyle: 'medium', timeStyle: 'short' })} UTC</time></p>
        {r.sentAt && <p>Sent {formatDate(r.sentAt, { dateStyle: 'medium', timeStyle: 'short' })} UTC</p>}
        {r.viewedAt && <p>Viewed {formatDate(r.viewedAt, { dateStyle: 'medium', timeStyle: 'short' })} UTC</p>}
        {r.startedAt && <p>Started {formatDate(r.startedAt, { dateStyle: 'medium', timeStyle: 'short' })} UTC</p>}
        {r.signedAt && <p>Signed {formatDate(r.signedAt, { dateStyle: 'medium', timeStyle: 'short' })} UTC</p>}
        {r.status === 'Signed' && <a className="secondary" href={`/api/matters/${matterId}/documents/${documentId}/signature-requests/${r.id}/signed-pdf`}>Download signed PDF</a>}
        {r.status === 'Delivery failed' && <p>Check the email address and mail settings, then revoke this request to prepare a replacement.</p>}
        {isActive(r.status) && <button className="secondary" disabled={pending} onClick={() => {
          revoke.reset()
          setConfirm({ id: r.id, signer: r.signerName })
        }}>Revoke request for {r.signerName}</button>}
      </li>)}</ul>}
      <p>Showing the 25 most recent requests for this version.</p>
    </>}
    {confirm && <Dialog title="Revoke signature request?" locked={revoke.isPending} onClose={() => setConfirm(null)}>
      <p>The link for {confirm.signer} will stop working. You can prepare a new invitation for this PDF version.</p>
      {revoke.isError && <p role="alert">Could not revoke the request. Try again.</p>}
      <div className="work-form-actions">
        <button className="secondary" disabled={revoke.isPending} onClick={() => setConfirm(null)}>Cancel</button>
        <button className="work-danger" disabled={revoke.isPending} onClick={() => { create.reset(); revoke.mutate(confirm.id) }}>
          {revoke.isPending ? 'Revoking…' : 'Confirm revoke'}
        </button>
      </div>
    </Dialog>}
  </section>
}

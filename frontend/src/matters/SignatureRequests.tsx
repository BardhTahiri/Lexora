import { useEffect, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, ApiError } from '../api'

export function SignatureRequests({ matterId, documentId, documentLabel }: { matterId: string; documentId: string; documentLabel: string }) {
  const cache = useQueryClient()
  const [name, setName] = useState('')
  const [email, setEmail] = useState('')
  const [message, setMessage] = useState('')
  const key = ['documents', matterId, 'signature-requests', documentId]
  const requests = useQuery({ queryKey: key, queryFn: ({ signal }) => api.signatureRequests(matterId, documentId, signal), refetchInterval: 30_000 })
  const create = useMutation({ mutationFn: () => api.createSignatureRequest(matterId, documentId, name, email), onSuccess: async () => {
    setName(''); setEmail(''); setMessage('Request prepared. Check its email status below.'); await cache.invalidateQueries({ queryKey: key })
  } })
  const revoke = useMutation({ mutationFn: (id: string) => api.revokeSignatureRequest(matterId, documentId, id), onSuccess: async () => {
    setMessage('Request revoked.'); await cache.invalidateQueries({ queryKey: key })
  } })
  const error = create.error ?? revoke.error ?? requests.error
  useEffect(() => { if (error instanceof ApiError && error.status === 401) void cache.invalidateQueries({ queryKey: ['session'] }) }, [error, cache])
  const pending = create.isPending || revoke.isPending
  const isActive = (status: string) => status !== 'Revoked' && status !== 'Expired' && status !== 'Signed'
  return <section aria-label="Signature requests" className="matter-notes">
    <h4>Signature requests</h4>
    <p><strong>{documentLabel}</strong></p>
    <p>Prepare one signer for this PDF version. Requests expire after 7 days. Prepared requests wait for the email worker. Sent means the mail server accepted the invitation.</p>
    <form onSubmit={event => { event.preventDefault(); setMessage(''); revoke.reset(); create.mutate() }}>
      <label>Signer name<input required maxLength={120} value={name} disabled={pending} onChange={event => setName(event.target.value)} /></label>
      <label>Signer email<input type="email" required maxLength={254} value={email} disabled={pending} onChange={event => setEmail(event.target.value)} /></label>
      <button className="primary" disabled={pending || requests.isPending || requests.isError || requests.data?.some(r => isActive(r.status))}>{create.isPending ? 'Preparing…' : 'Prepare signature request'}</button>
    </form>
    {message && <p role="status">{message}</p>}
    {error && <p role="alert">{error instanceof ApiError && error.status === 409 ? 'This version already has an active request. Refresh the list before continuing.' : 'Could not update requests. Check the signer details and connection, then retry.'}</p>}
    {requests.isPending ? <p>Loading requests…</p> : requests.isError ? <button onClick={() => void requests.refetch()}>Retry requests</button> : <>
      {requests.data.length === 0 ? <p>No signature requests for this version.</p> : <ul className="note-list">{requests.data.map(r => <li key={r.id}>
        <strong>{r.signerName}</strong><p>{r.email}</p><p>{r.status} · Expires {new Date(r.expiresAt).toLocaleString()}</p>
        {r.sentAt && <p>Sent {new Date(r.sentAt).toLocaleString()}</p>}
        {r.viewedAt && <p>Viewed {new Date(r.viewedAt).toLocaleString()}</p>}
        {r.startedAt && <p>Started {new Date(r.startedAt).toLocaleString()}</p>}
        {r.signedAt && <p>Signed {new Date(r.signedAt).toLocaleString()}</p>}
        {r.status === 'Signed' && <a href={`/api/matters/${matterId}/documents/${documentId}/signature-requests/${r.id}/signed-pdf`}>Download signed PDF</a>}
        {r.status === 'Delivery failed' && <p>Check the email address and mail settings, then revoke this request to prepare a replacement.</p>}
        {isActive(r.status) && <button className="secondary" disabled={pending} onClick={() => { create.reset(); revoke.mutate(r.id) }}>Revoke request for {r.signerName}</button>}
      </li>)}</ul>}
      <p>Showing the 25 most recent requests for this version.</p>
    </>}
  </section>
}

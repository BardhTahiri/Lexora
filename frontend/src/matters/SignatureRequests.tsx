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
  const [signature, setSignature] = useState('')
  const [consent, setConsent] = useState(false)
  const [nameError, setNameError] = useState(false)
  const [confirm, setConfirm] = useState<{ id: string; signer: string } | null>(null)
  const key = ['documents', matterId, 'signature-requests', documentId]
  const adminKey = ['documents', matterId, 'admin-signature', documentId]
  const path = `/api/matters/${matterId}/documents/${documentId}`
  const session = useQuery({ queryKey: ['session'], queryFn: ({ signal }) => api.session(signal) })
  const adminSignature = useQuery({ queryKey: adminKey, queryFn: ({ signal }) => api.adminSignature(matterId, documentId, signal) })
  const requests = useQuery({ queryKey: key, queryFn: ({ signal }) => api.signatureRequests(matterId, documentId, signal), refetchInterval: 30_000 })
  async function refreshSigning() {
    await Promise.all([cache.invalidateQueries({ queryKey: key }), cache.invalidateQueries({ queryKey: adminKey })])
  }
  const sign = useMutation({
    mutationFn: () => api.signAsAdmin(matterId, documentId, signature.trim(), consent),
    onSuccess: result => {
      cache.setQueryData(adminKey, result)
      setMessage('Admin signature saved.')
    },
    onError: () => refreshSigning(),
  })
  const create = useMutation({ mutationFn: () => api.createSignatureRequest(matterId, documentId, name, email), onSuccess: async () => {
    setName(''); setEmail(''); setMessage('Request prepared. Check its email status below.'); await cache.invalidateQueries({ queryKey: key })
  }, onError: error => {
    if (error instanceof ApiError && error.status === 409) void refreshSigning()
  } })
  const revoke = useMutation({ mutationFn: (id: string) => api.revokeSignatureRequest(matterId, documentId, id), onSuccess: async () => {
    setConfirm(null); setMessage('Request revoked.'); await cache.invalidateQueries({ queryKey: key })
  } })
  const error = sign.error ?? create.error ?? revoke.error ?? requests.error
  useEffect(() => { if (error instanceof ApiError && error.status === 401) void cache.invalidateQueries({ queryKey: ['session'] }) }, [error, cache])
  const pending = create.isPending || revoke.isPending || sign.isPending
  const isActive = (status: string) => status !== 'Revoked' && status !== 'Expired' && status !== 'Signed'
  const invited = requests.data?.some(r => isActive(r.status))
  const clientSigned = requests.data?.some(r => r.status === 'Signed')
  const accountName = session.data?.displayName
  return <section aria-label="Signature requests" className="matter-notes">
    <h2>Signature requests</h2>
    <p><strong>{documentLabel}</strong></p>
    <section className="work-admin-signature" aria-label="Admin signature">
      <h3>Admin signature</h3>
      {sign.isError && <p role="alert">{sign.error instanceof ApiError && sign.error.status === 409
        ? 'This version is already signed or has an active client invitation.'
        : 'Could not confirm the signature. Check the status before retrying.'}</p>}
      {adminSignature.isPending || requests.isPending ? <p role="status">Checking signing status…</p>
        : adminSignature.isError || requests.isError ? <button className="secondary" onClick={() => void refreshSigning()}>Retry signing status</button>
        : adminSignature.data ? <>
          <p>Signed by <strong>{adminSignature.data.signerName}</strong> on <time dateTime={adminSignature.data.signedAt}>
            {formatDate(adminSignature.data.signedAt, { dateStyle: 'medium', timeStyle: 'short' })} UTC
          </time></p>
          <a className="secondary" href={path + '/admin-signature/pdf'}>Download Admin-signed PDF</a>
        </> : clientSigned ? <p>This version was signed by a client.</p>
        : invited ? <p>Revoke the active client invitation or wait for it to expire before signing as Admin.</p>
        : accountName && <form className="work-form" onSubmit={event => {
          event.preventDefault()
          if (signature.trim().toLowerCase() !== accountName.trim().toLowerCase()) { setNameError(true); return }
          setMessage('')
          sign.mutate()
        }}>
          <p className="work-muted">Review the selected PDF, then type your account name: <strong>{accountName}</strong>.</p>
          <a className="secondary" href={path} target="_blank" rel="noopener noreferrer">Review PDF (opens new tab)</a>
          <label>Typed Admin signature<input required maxLength={120} autoComplete="off" value={signature}
            disabled={pending} aria-invalid={nameError} onChange={event => { setSignature(event.target.value); setNameError(false) }} /></label>
          {nameError && <p role="alert">Type your account name exactly as shown.</p>}
          <label className="work-admin-consent"><input type="checkbox" required checked={consent}
            disabled={pending} onChange={event => setConsent(event.target.checked)} />
            I reviewed this version and consent to sign it electronically.
          </label>
          <button className="primary" disabled={pending || !consent || !signature.trim()}>
            {sign.isPending ? 'Signing…' : 'Sign as Admin'}
          </button>
        </form>}
    </section>
    <p>Prepare one signer for this PDF version. Requests expire after 7 days. Prepared requests wait for the email worker. Sent means the mail server accepted the invitation.</p>
    <form className="work-signature-form" onSubmit={event => { event.preventDefault(); setMessage(''); revoke.reset(); create.mutate() }}>
      <label>Signer name<input name="signerName" autoComplete="off" required maxLength={120} value={name} disabled={pending} onChange={event => setName(event.target.value)} /></label>
      <label>Signer email<input name="signerEmail" type="email" autoComplete="off" spellCheck={false} required maxLength={254} value={email} disabled={pending} onChange={event => setEmail(event.target.value)} /></label>
      <button className="primary" disabled={pending || requests.isPending || requests.isError || adminSignature.isPending || adminSignature.isError || invited || clientSigned || !!adminSignature.data}>{create.isPending ? 'Preparing…' : 'Prepare signature request'}</button>
    </form>
    {message && <p role="status">{message}</p>}
    {(create.error || revoke.error || requests.error) && <p role="alert">{create.error instanceof ApiError && create.error.status === 409 ? 'This version is already signed or has an active request.' : 'Could not update requests. Check the signer details and connection, then retry.'}</p>}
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

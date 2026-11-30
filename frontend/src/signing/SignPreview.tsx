import { useState } from 'react'
import { useMutation, useQuery } from '@tanstack/react-query'
import { api, ApiError } from '../api'

// This module is imported by the workspace too. Only consume a fragment on /sign.
const initialToken = window.location.pathname === '/sign' ? window.location.hash.slice(1) : ''
if (window.location.pathname === '/sign' && window.location.hash)
  window.history.replaceState(null, '', window.location.pathname)

export function SignPreview() {
  const [token] = useState(initialToken)
  const [signerName, setSignerName] = useState('')
  const [typedSignature, setTypedSignature] = useState('')
  const [consent, setConsent] = useState(false)
  const preview = useQuery({ queryKey: ['public-signature'], queryFn: () => api.inspectSignature(token), enabled: !!token, retry: false, gcTime: 0 })
  const download = useMutation({
    mutationFn: async (filename: string) => {
      const url = URL.createObjectURL(await api.signaturePdf(token))
      const link = document.createElement('a')
      link.href = url
      link.download = filename
      link.click()
      // Allow the browser to start reading the object URL before releasing it.
      window.setTimeout(() => URL.revokeObjectURL(url), 1000)
    },
  })
  const start = useMutation({ mutationFn: () => api.startSignature(token) })
  const complete = useMutation({ mutationFn: () => api.completeSignature(token, signerName, typedSignature) })
  return <main className="public-signature">
    <p className="brand">Lexora</p>
    <h1>Document review</h1>
    {!token || preview.isError ? <p role="alert">This link is unavailable or has expired. Ask the firm for a new invitation.</p> :
      preview.isPending ? <p>Checking your invitation…</p> : <>
        <p>For {preview.data.signerName}</p>
        <h2>{preview.data.documentName}</h2>
        <p>Version {preview.data.version} · Available until {new Date(preview.data.expiresAt).toLocaleString()}</p>
        {preview.data.signedAt ? <p role="status">Signed on {new Date(preview.data.signedAt).toLocaleString()}.</p> : <>
        <p>Download this version and open it in your PDF reader to review it.</p>
        <button className="secondary" type="button" disabled={download.isPending || complete.isSuccess} onClick={() => download.mutate(preview.data.documentName)}>
          {download.isPending ? 'Preparing download…' : 'Download PDF'}
        </button>
        <div role="status">{download.isSuccess ? 'PDF download started.' : ''}</div>
        {download.isError && <p role="alert">{download.error instanceof ApiError && download.error.status === 404
          ? 'This link is unavailable or has expired. Ask the firm for a new invitation.'
          : 'Could not download the PDF. Try again in a moment.'}</p>}
        {download.isSuccess && !start.isSuccess && !complete.isSuccess && <button className="primary" type="button" disabled={start.isPending} onClick={() => start.mutate()}>
          {start.isPending ? 'Starting…' : 'Start signing'}
        </button>}
        {start.isError && <p role="alert">This invitation cannot be started. Ask the firm for a new link.</p>}
        {start.isSuccess && !complete.isSuccess && <form className="signature-form" onSubmit={event => { event.preventDefault(); complete.mutate() }}>
          <label>Your full name<input required maxLength={120} value={signerName} onChange={event => setSignerName(event.target.value)} /></label>
          <label>Type your full name as your signature<input required maxLength={120} value={typedSignature} onChange={event => setTypedSignature(event.target.value)} /></label>
          <label className="signature-consent"><input type="checkbox" required checked={consent} onChange={event => setConsent(event.target.checked)} />
            I reviewed this PDF version and agree to sign it electronically.</label>
          <button className="primary" disabled={complete.isPending || !consent || signerName.trim().toLowerCase() !== typedSignature.trim().toLowerCase()} type="submit">{complete.isPending ? 'Signing…' : 'Sign document'}</button>
          {complete.isError && <p role="alert">{complete.error instanceof ApiError && complete.error.status === 400
            ? 'Enter the invited signer name and your typed signature.' : 'Signing failed. Check the link and try again.'}</p>}
        </form>}
        {complete.isSuccess && <p role="status">Signed. The firm can now download the signed PDF.</p>}
        </>}
      </>}
  </main>
}

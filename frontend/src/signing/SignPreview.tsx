import { useState } from 'react'
import { useMutation, useQuery } from '@tanstack/react-query'
import { api, ApiError } from '../api'

// This module is imported by the workspace too. Only consume a fragment on /sign.
const initialToken = window.location.pathname === '/sign' ? window.location.hash.slice(1) : ''
if (window.location.pathname === '/sign' && window.location.hash)
  window.history.replaceState(null, '', window.location.pathname)

export function SignPreview() {
  const [token] = useState(initialToken)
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
  return <main className="public-signature">
    <p className="brand">Lexora</p>
    <h1>Document review</h1>
    {!token || preview.isError ? <p role="alert">This link is unavailable or has expired. Ask the firm for a new invitation.</p> :
      preview.isPending ? <p>Checking your invitation…</p> : <>
        <p>For {preview.data.signerName}</p>
        <h2>{preview.data.documentName}</h2>
        <p>Version {preview.data.version} · Available until {new Date(preview.data.expiresAt).toLocaleString()}</p>
        <p>Download this version and open it in your PDF reader to review it.</p>
        <button className="secondary" type="button" disabled={download.isPending} onClick={() => download.mutate(preview.data.documentName)}>
          {download.isPending ? 'Preparing download…' : 'Download PDF'}
        </button>
        <div role="status">{download.isSuccess ? 'PDF download started.' : ''}</div>
        {download.isError && <p role="alert">{download.error instanceof ApiError && download.error.status === 404
          ? 'This link is unavailable or has expired. Ask the firm for a new invitation.'
          : 'Could not download the PDF. Try again in a moment.'}</p>}
      </>}
  </main>
}

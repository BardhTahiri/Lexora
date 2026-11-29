import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { api } from '../api'

// This module is imported by the workspace too. Only consume a fragment on /sign.
const initialToken = window.location.pathname === '/sign' ? window.location.hash.slice(1) : ''
if (window.location.pathname === '/sign' && window.location.hash)
  window.history.replaceState(null, '', window.location.pathname)

export function SignPreview() {
  const [token] = useState(initialToken)
  const preview = useQuery({ queryKey: ['public-signature'], queryFn: () => api.inspectSignature(token), enabled: !!token, retry: false, gcTime: 0 })
  return <main className="public-signature">
    <p className="brand">Lexora</p>
    <h1>Document review</h1>
    {!token || preview.isError ? <p role="alert">This link is unavailable or has expired. Ask the firm for a new invitation.</p> :
      preview.isPending ? <p>Checking your invitation…</p> : <>
        <p>For {preview.data.signerName}</p>
        <h2>{preview.data.documentName}</h2>
        <p>Version {preview.data.version} · Available until {new Date(preview.data.expiresAt).toLocaleString()}</p>
        <p>Document signing will be available when the invitation service is enabled.</p>
      </>}
  </main>
}

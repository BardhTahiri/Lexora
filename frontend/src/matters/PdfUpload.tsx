import { useRef, useState } from 'react'
import { UploadCloud } from 'lucide-react'

export function PdfUpload({ label, action, pending, onUpload }: {
  label: string; action: string; pending: boolean; onUpload: (file: File) => void
}) {
  const input = useRef<HTMLInputElement>(null)
  const [file, setFile] = useState<File | null>(null)
  const [hover, setHover] = useState(false)
  const [error, setError] = useState('')
  return <form className="work-upload-form" aria-busy={pending} onSubmit={event => {
    event.preventDefault()
    if (!file || file.size === 0 || file.size > 5 * 1024 * 1024) {
      setError('Choose a PDF between 1 byte and 5 MiB.')
      return
    }
    setError('')
    onUpload(file)
  }}>
    <div className={'work-drop' + (hover ? ' is-dragging' : '')}
      onDragOver={event => { event.preventDefault(); if (!pending) setHover(true) }}
      onDragLeave={event => { if (!event.currentTarget.contains(event.relatedTarget as Node | null)) setHover(false) }}
      onDrop={event => {
        event.preventDefault()
        setHover(false)
        if (pending) return
        setError('')
        if (event.dataTransfer.files.length !== 1) { setError('Drop one PDF at a time.'); return }
        setFile(event.dataTransfer.files[0])
        if (input.current) input.current.value = ''
      }}>
      <span className="work-upload-icon"><UploadCloud size={21} aria-hidden="true" /></span>
      <div className="work-drop-copy"><strong>{file?.name ?? 'Drop a PDF here'}</strong><p>Up to 5 MiB and 200 pages. Unencrypted PDFs only.</p></div>
      <label className="work-file-picker">
        <span className="secondary">Browse files</span>
        <input ref={input} className="sr-only" aria-label={label} name="file" type="file" accept=".pdf,application/pdf"
          disabled={pending} onChange={event => { setError(''); setFile(event.target.files?.[0] ?? null) }} />
      </label>
      <button className="primary" disabled={!file || pending}>{pending ? 'Uploading…' : action}</button>
    </div>
    {error && <p role="alert">{error}</p>}
  </form>
}

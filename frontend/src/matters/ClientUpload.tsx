import { useMutation, useQuery } from '@tanstack/react-query'
import { api, ApiError } from '../api'
import { Brand } from '../components/Brand'
import { ListFeedback } from '../components/WorkspaceUI'
import { PdfUpload } from './PdfUpload'
import '../workspace.css'

const token = window.location.pathname === '/upload' ? window.location.hash.slice(1) : ''
if (token) window.history.replaceState(null, '', '/upload')

export function ClientUpload() {
  const validToken = /^[a-f\d]{64}$/i.test(token)
  const preview = useQuery({
    queryKey: ['public-upload'], enabled: validToken, gcTime: 0,
    queryFn: ({ signal }) => api.inspectUpload(token, signal),
  })
  const submit = useMutation({ mutationFn: (file: File) => api.submitUpload(token, file) })
  const unavailable = !validToken || [preview.error, submit.error].some(error => error instanceof ApiError && error.status === 404)
  return <main className="public-signature work-shell work-client-upload">
    <Brand />
    <h1>Send a document</h1>
    {submit.isSuccess ? <p role="status">PDF received. The firm can now access it.</p>
      : unavailable ? <p role="alert">This link is unavailable. Ask the firm for a new upload link if you still need to send a PDF.</p>
      : preview.isError ? <ListFeedback title="Couldn’t check the upload link." retry={() => void preview.refetch()} />
      : preview.isPending ? <p role="status">Checking your upload link…</p>
      : <>
        <h2>{preview.data.label}</h2>
        {preview.data.correctionInstructions && <p className="work-correction-instructions">
          <strong>Requested correction</strong><br />{preview.data.correctionInstructions}
        </p>}
        <p>Choose one PDF to send to the firm.</p>
        <PdfUpload label="Client PDF" action="Send PDF" pending={submit.isPending} onUpload={submit.mutate} />
        {submit.isError && <p role="alert">{submit.error instanceof ApiError && [400, 413].includes(submit.error.status)
          ? 'Choose a valid, unencrypted PDF up to 5 MiB and 200 pages.' : 'Couldn’t confirm the upload. Try again in a moment.'}</p>}
      </>}
  </main>
}

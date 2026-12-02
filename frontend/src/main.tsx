import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { QueryCache, QueryClient, QueryClientProvider, useQuery } from '@tanstack/react-query'
import './styles.css'
import './visual.css'
import { Landing } from './landing/Landing'
import { api, ApiError } from './api'
import { Feedback } from './components/Feedback'
import { SignIn } from './auth/SignIn'
import { Workspace } from './dashboard/Workspace'
import { SignPreview } from './signing/SignPreview'
import { ClientUpload } from './matters/ClientUpload'

function endSession() {
  client.removeQueries({ queryKey: ['documents'] })
  client.removeQueries({ queryKey: ['upload-requests'] })
  client.removeQueries({ queryKey: ['notifications'] })
  client.removeQueries({ queryKey: ['matter-activity'] })
  client.removeQueries({ queryKey: ['notes'] })
  client.removeQueries({ queryKey: ['tasks'] })
  client.removeQueries({ queryKey: ['matters'] })
  client.removeQueries({ queryKey: ['clients'] })
  client.removeQueries({ queryKey: ['dashboard'] })
  client.setQueryData(['session'], null)
  window.history.replaceState(null, '', window.location.pathname)
}
const client = new QueryClient({
  defaultOptions: { queries: { retry: false, staleTime: 0 } },
  queryCache: new QueryCache({ onError: error => {
    if (error instanceof ApiError && error.status === 401) endSession()
  } }),
})
function App() {
  const session = useQuery({ queryKey: ['session'], queryFn: ({ signal }) => api.session(signal) })
  if (session.isError) return <main><Feedback message="Your session couldn’t be checked." retry={() => void session.refetch()} /></main>
  if (session.isPending) return <main><Feedback message="Opening Lexora…" /></main>
  return session.data ? <Workspace admin={session.data} onLogout={endSession} />
    : <SignIn onSuccess={admin => { client.removeQueries({ queryKey: ['dashboard'] }); client.setQueryData(['session'], admin) }} />
}
// Preserve existing bookmarked workspace hashes while allowing landing anchors to reload.
const workspaceHashes = ['#overview', '#matters', '#deadlines', '#clients', '#register', '#main']
const showLanding = ['/', '/index.html'].includes(window.location.pathname) &&
  !workspaceHashes.includes(window.location.hash) && !window.location.hash.startsWith('#matter/')
createRoot(document.getElementById('root')!).render(<StrictMode><QueryClientProvider client={client}>{window.location.pathname === '/sign' ? <SignPreview />
  : window.location.pathname === '/upload' ? <ClientUpload /> : showLanding ? <Landing /> : <App />}</QueryClientProvider></StrictMode>)

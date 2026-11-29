import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { QueryCache, QueryClient, QueryClientProvider, useQuery } from '@tanstack/react-query'
import '@fontsource/newsreader/latin-400.css'
import './styles.css'
import { api, ApiError } from './api'
import { Feedback } from './components/Feedback'
import { SignIn } from './auth/SignIn'
import { Workspace } from './dashboard/Workspace'
import { SignPreview } from './signing/SignPreview'

function endSession() {
  client.removeQueries({ queryKey: ['documents'] })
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
createRoot(document.getElementById('root')!).render(<StrictMode><QueryClientProvider client={client}>{window.location.pathname === '/sign' ? <SignPreview /> : <App />}</QueryClientProvider></StrictMode>)

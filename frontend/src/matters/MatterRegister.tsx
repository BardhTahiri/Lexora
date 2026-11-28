import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { api, type Matter } from '../api'
import { Feedback } from '../components/Feedback'
import { MatterDetail } from '../dashboard/MatterDetail'
import { statusLabels } from '../format'

export function MatterRegister() {
  const [search, setSearch] = useState('')
  const [status, setStatus] = useState('')
  const [page, setPage] = useState(1)
  const [selected, setSelected] = useState<Matter | null>(null)
  const query = useQuery({ queryKey: ['matters', search, status, page],
    queryFn: ({ signal }) => api.matters(search, status, page, signal) })
  return <section className="clients">
    <h1>Matter register</h1>
    <section className="panel matter-form" aria-label="Search the register">
      <label>Title, reference or client<input type="search" maxLength={160} value={search}
        onChange={event => { setSearch(event.target.value); setPage(1) }} /></label>
      <label>Status<select value={status} onChange={event => { setStatus(event.target.value); setPage(1) }}>
        <option value="">All statuses</option>
        {Object.entries(statusLabels).map(([value, label]) => <option value={value} key={value}>{label}</option>)}
      </select></label>
      {query.isPending ? <Feedback message="Loading matters…" /> : query.isError
        ? <Feedback message="Couldn’t load matters." retry={() => void query.refetch()} />
        : <>{query.data.items.length ? <ul>{query.data.items.map(m => <li key={m.id}>
          <div><button className="matter-link" onClick={() => setSelected(m)}>{m.title}</button>
            <span className="row-sub">{m.reference} · {m.client}</span></div>
          <span className={'badge ' + m.status}>{statusLabels[m.status]}</span>
        </li>)}</ul> : <p>No matching matters.</p>}
        {(page > 1 || query.data.hasNext) && <nav aria-label="Register pages">
          <button className="secondary" disabled={page === 1} onClick={() => setPage(page - 1)}>Previous</button>
          <span>Page {page}</span>
          <button className="secondary" disabled={!query.data.hasNext} onClick={() => setPage(page + 1)}>Next</button>
        </nav>}</>}
    </section>
    {selected && <MatterDetail matter={selected} onClose={() => setSelected(null)} />}
  </section>
}

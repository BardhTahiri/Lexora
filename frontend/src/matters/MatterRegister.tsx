import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { ArrowUpRight, Plus } from 'lucide-react'
import { api } from '../api'
import { Deadline, ListFeedback, MatterStatus, PageHeader, Pagination, Priority, SearchField, SelectField, Table } from '../components/WorkspaceUI'
import { formatDate, statusLabels } from '../format'
import { OpenMatter } from './OpenMatter'

export function MatterRegister({ onExpired }: { onExpired: () => void }) {
  const [creating, setCreating] = useState(false)
  const [search, setSearch] = useState('')
  const [status, setStatus] = useState('')
  const [priority, setPriority] = useState('')
  const [sort, setSort] = useState('newest')
  const [page, setPage] = useState(1)
  const query = useQuery({
    queryKey: ['matters', search, status, page, priority, sort],
    queryFn: ({ signal }) => api.matters(search, status, page, signal, priority, sort),
  })
  const filtered = Boolean(search || status || priority)
  function reset() { setSearch(''); setStatus(''); setPriority(''); setPage(1) }

  return <section className="work-page">
    <PageHeader title="Matter register" description="Find case files, check deadlines and open new matters."
      actions={<button className="primary" onClick={() => setCreating(true)}><Plus size={16} aria-hidden="true" />New matter</button>} />
    <section className="work-data-region" aria-label="Matter register results">
      <div className="work-toolbar">
        <SearchField label="Title, reference or client" value={search} onChange={value => { setSearch(value); setPage(1) }} />
        <div className="work-filters">
          <SelectField label="Status" value={status} onChange={value => { setStatus(value); setPage(1) }}>
            <option value="">All statuses</option>
            {Object.entries(statusLabels).map(([value, label]) => <option value={value} key={value}>{label}</option>)}
          </SelectField>
          <SelectField label="Priority" value={priority} onChange={value => { setPriority(value); setPage(1) }}>
            <option value="">All priorities</option><option value="high">High</option><option value="normal">Normal</option>
          </SelectField>
          <SelectField label="Sort" value={sort} onChange={value => { setSort(value); setPage(1) }}>
            <option value="newest">Newest opened</option><option value="oldest">Oldest opened</option>
            <option value="title">Title A–Z</option><option value="deadline">Deadline</option>
          </SelectField>
          {filtered && <button className="secondary" onClick={reset}>Clear filters</button>}
        </div>
      </div>
      {query.isPending ? <ListFeedback title="Loading matters…" loading /> : query.isError
        ? <ListFeedback title="Couldn’t load matters." retry={() => void query.refetch()} />
        : query.data.items.length ? <Table label="Matter register" columns={['Matter / Reference', 'Client', 'Status', 'Priority', 'Opened', 'Deadline', 'Actions']}>
          {query.data.items.map(matter => <tr key={matter.id}>
            <td className="work-record"><a href={'#matter/' + matter.id}>{matter.title}</a><small>{matter.reference}</small></td>
            <td data-label="Client">{matter.client}</td>
            <td data-label="Status"><MatterStatus status={matter.status} /></td>
            <td data-label="Priority"><Priority priority={matter.priority} /></td>
            <td data-label="Opened"><time dateTime={matter.openedAt}>{formatDate(matter.openedAt, { dateStyle: 'medium' })}</time></td>
            <td data-label="Deadline"><Deadline matter={matter} /></td>
            <td className="work-record-action"><a className="icon-button" href={'#matter/' + matter.id} aria-label={'View ' + matter.title}><ArrowUpRight size={17} aria-hidden="true" /></a></td>
          </tr>)}
        </Table> : <ListFeedback title={filtered ? 'No matching matters.' : 'No matters on this page.'}
          description={filtered ? 'Change or clear the filters to see other matters.' : 'Open a new matter to add it to the register.'} />}
      {(page > 1 || query.data?.hasNext) && <Pagination label="Register pages" page={page}
        hasNext={query.data?.hasNext === true} change={setPage} />}
    </section>
    {creating && <OpenMatter onCancel={() => setCreating(false)} onExpired={onExpired} />}
  </section>
}

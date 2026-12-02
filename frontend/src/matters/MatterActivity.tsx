import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { api } from '../api'
import { ListFeedback, Pagination } from '../components/WorkspaceUI'
import { formatDate } from '../format'

const eventDetails: Record<string, { title: string; tab: string }> = {
  'document-uploaded': { title: 'PDF uploaded', tab: 'documents' },
  'document-version-added': { title: 'New PDF version uploaded', tab: 'documents' },
  'document-renamed': { title: 'PDF renamed', tab: 'documents' },
  'upload-requested': { title: 'Client PDF requested', tab: 'requests' },
  'upload-revoked': { title: 'Client upload link revoked', tab: 'requests' },
  'client-uploaded': { title: 'Client PDF received', tab: 'requests' },
  'submission-accepted': { title: 'Submission accepted', tab: 'requests' },
  'correction-requested': { title: 'Correction requested', tab: 'requests' },
  'task-added': { title: 'Task added', tab: 'tasks' },
  'task-completed': { title: 'Task completed', tab: 'tasks' },
  'task-reopened': { title: 'Task reopened', tab: 'tasks' },
  'signature-requested': { title: 'Client signature requested', tab: 'signatures' },
  'signature-revoked': { title: 'Client signature request revoked', tab: 'signatures' },
  'client-signed': { title: 'Client signed a document', tab: 'signatures' },
  'admin-signed': { title: 'Admin signed a document', tab: 'signatures' },
}

export function MatterActivity({ matterId }: { matterId: string }) {
  const [page, setPage] = useState(1)
  const activity = useQuery({
    queryKey: ['matter-activity', matterId, page],
    queryFn: ({ signal }) => api.matterActivity(matterId, page, signal),
    refetchInterval: 15_000,
  })
  return <section className="work-feature" aria-labelledby="activity-title">
    <header className="work-feature-head"><h2 id="activity-title">Matter activity</h2></header>
    <div className="work-data-region work-activity">
      {activity.isPending ? <ListFeedback title="Loading activity…" loading />
        : activity.isError ? <ListFeedback title="Couldn’t load activity." retry={() => void activity.refetch()} />
        : <>
          {!activity.data.items.length ? <ListFeedback title="No activity on this page." />
            : <ol className="work-inbox-list">{activity.data.items.map(item => {
              const event = eventDetails[item.kind]
              return <li key={item.id}>
                <div>
                  {event ? <a href={`#matter/${matterId}/${event.tab}`}>{event.title}</a> : <strong>Matter updated</strong>}
                  {item.label && <p>{item.label}</p>}
                </div>
                <time className="work-muted" dateTime={item.createdAt}>
                  {formatDate(item.createdAt, { dateStyle: 'medium', timeStyle: 'short' })} UTC
                </time>
              </li>
            })}</ol>}
          {(page > 1 || activity.data.hasNext) && <Pagination label="Activity pages" page={page}
            hasNext={activity.data.hasNext} change={setPage} />}
        </>}
    </div>
  </section>
}

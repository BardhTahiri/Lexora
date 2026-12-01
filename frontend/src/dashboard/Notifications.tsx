import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Bell } from 'lucide-react'
import { api, ApiError, type AdminNotification } from '../api'
import { Dialog, ListFeedback, Pagination } from '../components/WorkspaceUI'
import { formatDate } from '../format'

export function NotificationBell() {
  const [open, setOpen] = useState(false)
  const inbox = useQuery({
    queryKey: ['notifications', 1], queryFn: ({ signal }) => api.notifications(1, signal),
    refetchInterval: 15_000, refetchIntervalInBackground: false,
  })
  const unread = inbox.data?.unreadCount ?? 0
  return <>
    <button type="button" className="icon-button work-inbox-toggle" onClick={() => setOpen(true)}
      aria-label={unread ? `Notifications, ${unread} unread` : 'Notifications'} aria-haspopup="dialog">
      <Bell size={18} aria-hidden="true" />
      {unread > 0 && <span aria-hidden="true">{unread > 99 ? '99+' : unread}</span>}
    </button>
    {open && <Dialog title="Notifications" onClose={() => setOpen(false)}>
      <NotificationList onNavigate={() => setOpen(false)} />
    </Dialog>}
  </>
}

export function NotificationList({ matterId, onNavigate }: { matterId?: string; onNavigate?: () => void }) {
  const [page, setPage] = useState(1)
  const cache = useQueryClient()
  const notices = useQuery({
    queryKey: matterId ? ['notifications', page, matterId] : ['notifications', page],
    queryFn: ({ signal }) => api.notifications(page, signal, matterId),
    refetchInterval: 15_000,
  })
  const markRead = useMutation({
    mutationFn: api.markNotificationRead,
    onSuccess: () => cache.invalidateQueries({ queryKey: ['notifications'] }),
    onError: error => {
      if (error instanceof ApiError && error.status === 401) void cache.invalidateQueries({ queryKey: ['session'] })
      if (error instanceof ApiError && error.status === 404) void cache.invalidateQueries({ queryKey: ['notifications'] })
    },
  })
  if (notices.isPending) return <ListFeedback title="Loading activity…" loading />
  if (notices.isError) return <ListFeedback title="Couldn’t load activity." retry={() => void notices.refetch()} />
  const { items, hasNext } = notices.data
  return <>
    {!items.length ? <ListFeedback title={matterId ? 'No client activity yet.' : 'No notifications on this page.'} />
      : <ul className="work-inbox-list">{items.map(notice => <li key={notice.id}>
        <div>
          <a href={notificationLink(notice)} onClick={onNavigate}>{notice.kind === 'client-uploaded' ? 'Client PDF received' : 'Client signed a document'}</a>
          {!matterId && <p>{notice.matterTitle}</p>}
          <p className="work-muted"><time dateTime={notice.createdAt}>{formatDate(notice.createdAt, { dateStyle: 'medium', timeStyle: 'short' })} UTC</time></p>
        </div>
        {!matterId && (notice.readAt ? <span className="work-muted">Read</span>
          : <button className="secondary" disabled={markRead.isPending}
            onClick={() => markRead.mutate(notice.id)}>{markRead.isPending && markRead.variables === notice.id ? 'Saving…' : 'Mark as read'}</button>)}
      </li>)}</ul>}
    {markRead.isError && <p role="alert">Couldn’t mark the notification as read. Refresh the inbox and try again.</p>}
    {(page > 1 || hasNext) && <Pagination label="Activity pages" page={page} hasNext={hasNext} change={setPage} />}
  </>
}

function notificationLink(notice: AdminNotification) {
  return `#matter/${notice.matterId}/${notice.kind === 'client-uploaded' ? 'requests' : 'signatures'}`
}

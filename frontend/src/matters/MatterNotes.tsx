import { useEffect, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, ApiError } from '../api'
import { formatDate } from '../format'

export function MatterNotes({ matterId }: { matterId: string }) {
  const [body, setBody] = useState('')
  const [page, setPage] = useState(1)
  const [message, setMessage] = useState('')
  const cache = useQueryClient()
  const notes = useQuery({ queryKey: ['notes', matterId, page],
    queryFn: ({ signal }) => api.notes(matterId, page, signal), retry: false })
  const add = useMutation({
    mutationFn: () => api.addNote(matterId, body.trim()),
    onSuccess: async () => {
      setBody(''); setPage(1); setMessage('Note added.')
      await cache.invalidateQueries({ queryKey: ['notes', matterId] })
    },
  })
  const error = add.error ?? notes.error
  useEffect(() => {
    if (error instanceof ApiError && error.status === 401)
      void cache.invalidateQueries({ queryKey: ['session'] })
  }, [error, cache])
  const unavailable = error instanceof ApiError && error.status === 404
  return <section className="matter-notes" aria-labelledby="notes-title">
    <h2 id="notes-title">Internal notes</h2>
    <p id="notes-help">Visible to workspace admins. Notes are kept as written; add a new note for corrections.</p>
    <form onSubmit={event => {
      event.preventDefault()
      if (!body.trim()) { setMessage('Enter a note before saving.'); return }
      setMessage(''); add.mutate()
    }}>
      <label htmlFor="note-body">New note</label>
      <textarea id="note-body" name="note" autoComplete="off" rows={4} required maxLength={4000} value={body}
        aria-describedby="notes-help note-count" disabled={add.isPending || unavailable}
        onChange={event => setBody(event.target.value)} />
      <div className="note-form-footer"><small id="note-count">{body.length}/4000 characters</small>
        <button className="primary" disabled={add.isPending || unavailable}>{add.isPending ? 'Saving…' : 'Add note'}</button></div>
    </form>
    {message && <p role="status">{message}</p>}
    {error && <p role="alert">{unavailable ? 'This matter is no longer available. Return to the matter register.'
      : error instanceof ApiError && error.status === 400 ? 'Enter a note of up to 4000 characters.'
        : 'Could not save or load notes. Your draft is kept here; please try again.'}</p>}
    {notes.isPending ? <p>Loading notes…</p> : notes.isError ?
      <button className="secondary" disabled={unavailable} onClick={() => void notes.refetch()}>Retry notes</button> : <>
        {notes.data.items.length === 0 ? <p>No notes on this page yet.</p> : <ol className="note-list">
          {notes.data.items.map(note => <li key={note.id}>
            <div className="note-meta"><strong>{note.authorName}</strong>
              <time dateTime={note.createdAt}>{formatDate(note.createdAt, { dateStyle: 'medium', timeStyle: 'short' })} UTC</time></div>
            <p className="note-body">{note.body}</p>
          </li>)}
        </ol>}
        {(page > 1 || notes.data.hasNext) && <nav className="task-pages" aria-label="Note pages">
          <button className="secondary" disabled={page === 1 || add.isPending} onClick={() => setPage(page - 1)}>Previous notes</button>
          <span>Page {page}</span>
          <button className="secondary" disabled={!notes.data.hasNext || add.isPending} onClick={() => setPage(page + 1)}>Next notes</button>
        </nav>}
      </>}
  </section>
}

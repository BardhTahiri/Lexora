import { useEffect, useRef, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, ApiError } from '../api'
import { formatDate } from '../format'

export function MatterTasks({ matterId }: { matterId: string }) {
  const [page, setPage] = useState(1)
  const [message, setMessage] = useState('')
  const [pendingCompletion, setPendingCompletion] = useState<{ id: string; completed: boolean } | null>(null)
  const form = useRef<HTMLFormElement>(null)
  const cache = useQueryClient()
  const tasks = useQuery({ queryKey: ['tasks', matterId, page],
    queryFn: ({ signal }) => api.tasks(matterId, page, signal), retry: false })
  const refresh = () => cache.invalidateQueries({ queryKey: ['tasks', matterId] })
  const add = useMutation({
    mutationFn: (input: { title: string; dueDate: string | null }) => api.addTask(matterId, input.title, input.dueDate),
    onSuccess: async () => { form.current?.reset(); setPage(1); setMessage('Task added.'); await refresh() },
  })
  const complete = useMutation({
    mutationFn: (input: { id: string; completed: boolean }) => api.completeTask(matterId, input.id, input.completed),
    onSuccess: async (_, input) => { setMessage(input.completed ? 'Task completed.' : 'Task reopened.'); await refresh() },
    onSettled: () => setPendingCompletion(null),
  })
  const error = add.error ?? complete.error ?? tasks.error
  useEffect(() => {
    if (error instanceof ApiError && error.status === 401)
      void cache.invalidateQueries({ queryKey: ['session'] })
  }, [error, cache])
  const unavailable = error instanceof ApiError && error.status === 404
  const busy = add.isPending || pendingCompletion !== null
  return <section className="matter-tasks" aria-labelledby="tasks-title">
    <h2 id="tasks-title">Tasks</h2>
    <p className="task-hint">Keep track of the next steps for this matter.</p>
    <form ref={form} onSubmit={event => {
      event.preventDefault()
      const values = new FormData(event.currentTarget)
      const title = String(values.get('taskTitle') ?? '').trim()
      if (!title) { setMessage('Enter a task title.'); return }
      setMessage(''); complete.reset()
      add.mutate({ title, dueDate: String(values.get('dueDate') ?? '') || null })
    }}>
      <fieldset disabled={busy || unavailable}>
        <label>Task title<input name="taskTitle" required maxLength={160} placeholder="e.g. Review the draft agreement" /></label>
        <div className="task-form-bottom">
          <label>Due date (optional)<input name="dueDate" type="date" /></label>
          <button className="primary">{add.isPending ? 'Adding…' : 'Add task'}</button>
        </div>
      </fieldset>
    </form>
    <p role="status" className="task-hint">{message}</p>
    {error && <div role="alert"><p>{unavailable ? 'This task or matter is no longer available. Return to the matter register.'
      : error instanceof ApiError && error.status === 400 ? 'Check the task title and date.' : 'Could not update or load tasks. Please try again.'}</p>
      {tasks.isError && !unavailable && <button className="secondary" onClick={() => void tasks.refetch()}>Retry tasks</button>}</div>}
    {tasks.isPending ? <p role="status">Loading tasks…</p> : tasks.data && <>
      {tasks.data.items.length === 0 ? <p>No tasks on this page. Add a next step above.</p> : <ul className="task-list">
        {tasks.data.items.map(task => <li key={task.id}>
          <label className={task.completedAt ? 'task-completed' : ''}>
            <input type="checkbox" checked={pendingCompletion?.id === task.id
              ? pendingCompletion.completed : !!task.completedAt} disabled={busy || unavailable}
              onChange={event => {
                const change = { id: task.id, completed: event.target.checked }
                setMessage(''); add.reset(); setPendingCompletion(change); complete.mutate(change)
              }} />
            <span>{task.title}<small>{task.completedAt ? 'Completed' : 'Outstanding'}
              {task.dueDate && ` · Due ${formatDate(task.dueDate, { dateStyle: 'medium' })}`}</small></span>
          </label>
        </li>)}
      </ul>}
      {(page > 1 || tasks.data.hasNext) && <nav aria-label="Task pages" className="task-pages">
        <button className="secondary" disabled={page === 1 || busy} onClick={() => setPage(page - 1)}>Previous tasks</button>
        <span>Page {page}</span>
        <button className="secondary" disabled={!tasks.data.hasNext || busy} onClick={() => setPage(page + 1)}>Next tasks</button>
      </nav>}
    </>}
  </section>
}

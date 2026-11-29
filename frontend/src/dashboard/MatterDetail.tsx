import { useEffect, useRef, useState } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { OpenMatter } from '../matters/OpenMatter'
import { MatterTasks } from '../matters/MatterTasks'
import { MatterNotes } from '../matters/MatterNotes'
import { MatterDocuments } from '../matters/MatterDocuments'
import { X } from 'lucide-react'
import { api, ApiError, type Matter } from '../api'
import { formatDate, statusLabels } from '../format'

export function MatterDetail({ matter, onClose }: { matter: Matter; onClose: () => void }) {
  const ref = useRef<HTMLDialogElement>(null)
  const [editing, setEditing] = useState(false)
  const cache = useQueryClient()
  const [confirmArchive, setConfirmArchive] = useState(false)
  const archive = useMutation({
    mutationFn: () => api.archiveMatter(matter.id),
    onSuccess: async () => {
      await Promise.all(['dashboard', 'matters'].map(key => cache.invalidateQueries({ queryKey: [key] })))
      close()
    },
    onError: error => {
      if (error instanceof ApiError && error.status === 401)
        void cache.invalidateQueries({ queryKey: ['session'] })
    },
  })
  useEffect(() => {
    const dialog = ref.current!
    dialog.showModal()
    return () => dialog.close()
  }, [])
  function close() {
    ref.current?.close()
    onClose()
  }
  return <dialog ref={ref} aria-labelledby="detail-title" onCancel={event => { event.preventDefault(); close() }}
    onClick={event => { if (event.target === event.currentTarget) close() }}>
    <div className="detail-content">
      <div className="detail-top"><span className="reference">{matter.reference}</span>
        <button aria-label="Close matter details" className="icon-button" onClick={close}><X size={19} /></button></div>
      <h2 id="detail-title">{matter.title}</h2>
      {editing ? <OpenMatter matter={matter} onCancel={close} onExpired={() => {
        close()
        void cache.invalidateQueries({ queryKey: ['session'] })
      }} /> : <><p>{matter.summary}</p>
      <dl>{Object.entries({
        Client: matter.client, Practice: matter.practice, Status: statusLabels[matter.status],
        Priority: matter.priority === 'high' ? 'High' : 'Normal',
        Opened: formatDate(matter.openedAt, { dateStyle: 'medium' }),
        Deadline: matter.deadline ? formatDate(matter.deadline, { dateStyle: 'medium' }) : 'No deadline',
      }).map(([key, value]) => <div key={key}><dt>{key}</dt><dd>{value}</dd></div>)}</dl>
      {confirmArchive ? <div>
        <p>Archive this matter? Its record is kept and it will disappear from the dashboard and deadlines.</p>
        <button className="secondary" disabled={archive.isPending} onClick={() => archive.mutate()}>
          {archive.isPending ? 'Archiving…' : 'Confirm archive'}
        </button>
        <button className="secondary" disabled={archive.isPending} onClick={() => { archive.reset(); setConfirmArchive(false) }}>Cancel</button>
        {archive.isError && <p role="alert">Couldn’t archive this matter. Please try again.</p>}
      </div> : <div>
        <button className="secondary" onClick={() => setEditing(true)}>Edit matter</button>
        <button className="secondary" onClick={() => setConfirmArchive(true)}>Archive matter</button>
      </div>}
      <MatterDocuments key={'documents-' + matter.id} matterId={matter.id} />
      <MatterTasks key={matter.id} matterId={matter.id} />
      <MatterNotes key={'notes-' + matter.id} matterId={matter.id} /></>}
    </div>
  </dialog>
}

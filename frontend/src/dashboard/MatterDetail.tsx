import { useEffect, useRef, useState } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { OpenMatter } from '../matters/OpenMatter'
import { X } from 'lucide-react'
import type { Matter } from '../api'
import { formatDate, statusLabels } from '../format'

export function MatterDetail({ matter, onClose }: { matter: Matter; onClose: () => void }) {
  const ref = useRef<HTMLDialogElement>(null)
  const [editing, setEditing] = useState(false)
  const cache = useQueryClient()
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
      <button className="secondary" onClick={() => setEditing(true)}>Edit matter</button></>}
    </div>
  </dialog>
}

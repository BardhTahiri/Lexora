import { LoaderCircle, RotateCcw } from 'lucide-react'

export function Feedback({ message, retry }: { message: string; retry?: () => void }) {
  return <div className="feedback" role={retry ? 'alert' : 'status'}>
    {!retry && <LoaderCircle className="spin" size={18} aria-hidden="true" />}
    <span>{message}</span>
    {retry && <button className="secondary" onClick={retry}><RotateCcw size={15} aria-hidden="true" /> Try again</button>}
  </div>
}

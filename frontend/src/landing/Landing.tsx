import { useEffect, useState } from 'react'
import { ArrowDown, ArrowUpRight, Check, FileText, FolderOpen, LockKeyhole, Menu, X } from 'lucide-react'
import { Brand } from '../components/Brand'

const views = [
  { title: 'Matter workspace', text: 'Client records, deadlines, tasks and internal notes stay connected to the matter.', items: ['Client record', 'Matter deadlines', 'Tasks & internal notes'] },
  { title: 'Document history', text: 'Upload a PDF, review its previous versions and keep the original file intact.', items: ['Original PDF', 'Version history', 'Private downloads'] },
  { title: 'Client signatures', text: 'Send an expiring email link. Your client reviews and signs without creating an account.', items: ['Review the document', 'Confirm name & consent', 'Preserve the signed PDF'] },
]

export function Landing() {
  const [menu, setMenu] = useState(false)
  const [view, setView] = useState(0)
  useEffect(() => {
    document.documentElement.classList.add('m-enter')
    const entrance = window.setTimeout(() => document.documentElement.classList.add('m-enter-done'), 700)
    const scripts = ['/taste/motion/motion.js', '/taste/moments/moments.js'].map(src => {
      const script = document.createElement('script')
      script.type = 'module'; script.src = src; document.body.appendChild(script)
      return script
    })
    return () => { window.clearTimeout(entrance); scripts.forEach(script => script.remove()) }
  }, [])
  return <div className="landing">
    <a href="#top" className="skip">Skip to content</a>
    <header className="landing-nav nav"><div className="wrap landing-wrap">
      <a href="/" aria-label="Lexora home"><Brand /></a>
      <button className="menu-toggle secondary" aria-label={menu ? 'Close menu' : 'Open menu'} aria-expanded={menu} aria-controls="landing-links" onClick={() => setMenu(!menu)}>{menu ? <X /> : <Menu />}</button>
      <nav id="landing-links" aria-label="Product navigation" className={menu ? 'is-open' : ''}>
        <a href="#platform" onClick={() => setMenu(false)}>Platform</a><a href="#signatures" onClick={() => setMenu(false)}>Signatures</a>
        <a className="primary" href="/workspace">Open workspace <ArrowUpRight size={17} /></a>
      </nav>
    </div></header>
    <main id="top" tabIndex={-1}>
      <section className="landing-hero hero" data-enter="" aria-labelledby="landing-title">
        <div className="wrap landing-wrap hero-layout">
          <div className="landing-intro"><p className="eyebrow"><span /> The legal workspace</p>
            <h1 id="landing-title">Matter software<br />for modern{' '}<br /><span>legal teams.</span></h1>
            <p className="landing-lead">Bring your matters, documents and client signatures into one workspace. Keep the details connected, from the first file to the signed PDF.</p>
            <p className="hero-fact"><LockKeyhole size={16} /> 7-day signing links. No client account.</p>
          </div>
          <div className="product-stage" aria-label="Lexora document workflow preview">
            <div className="stage-orbit" aria-hidden="true" />
            <div className="product-window app-frame" data-ui="lexora-document">
              <div className="window-bar"><span className="window-dots" aria-hidden="true">● ● ●</span><span>Lexora / Documents</span><LockKeyhole size={13} /></div>
              <div className="window-content"><div className="document-meta"><span><FolderOpen size={15} /> Matter file</span><span className="preview-pill">Version 1</span></div>
                <strong className="preview-title">Lease agreement</strong><p className="preview-muted">Document review</p>
                <div className="paper-preview"><div className="paper-top"><FileText size={22} /><span>PDF</span></div><strong className="paper-title">Lease agreement</strong><div className="paper-lines" aria-hidden="true"><i /><i /><i /><i /><i /><i /></div><div className="paper-signature">Your signature<span>Review · Confirm · Sign</span></div></div>
                <div className="preview-bottom"><span><Check size={14} /> Original preserved</span><span>01 / 01</span></div>
              </div>
            </div>
            
          </div>
          <div className="hero-action"><a className="primary" href="/workspace">Open workspace <ArrowUpRight size={19} /></a><a className="text-link" href="#platform">See the platform <ArrowDown size={16} /></a></div>
          <div className="hero-baseline"><span>Matter management / Electronic signing</span><span>Built around the file <ArrowDown size={14} /></span></div>
        </div>
      </section>
      <section id="platform" className="platform-section" aria-labelledby="platform-title"><div className="wrap landing-wrap">
        <p className="eyebrow">One connected workspace</p><h2 id="platform-title">Your entire matter<br /><span>in one workspace.</span></h2>
        <div className="platform-grid"><div className="feature-options">{views.map((item, index) => <button key={item.title} className={view === index ? 'feature-option active' : 'feature-option'} aria-pressed={view === index} onClick={() => setView(index)}><span className="feature-index">0{index + 1}</span><span><strong>{item.title}</strong><span>{item.text}</span></span><ArrowUpRight size={18} /></button>)}</div>
          <div className="feature-preview app-frame" data-ui="lexora-workspace" aria-live="polite"><div className="window-bar"><span>Workspace / {views[view].title}</span><FolderOpen size={16} /></div><div className="feature-preview-inner"><span className="preview-pill">Connected to the matter</span><h3>{views[view].title}</h3>{views[view].items.map((item, index) => <div className="preview-row" key={item}><span className="preview-number">0{index + 1}</span><span>{item}</span><Check size={16} /></div>)}<p><LockKeyhole size={15} /> Private administrator workspace</p></div></div>
        </div>
      </div></section>
      <section id="signatures" className="signature-section" aria-labelledby="signature-title"><div className="wrap landing-wrap">
        <p className="eyebrow">From review to record</p><h2 id="signature-title" data-moment="liquid-type">Every signature<br /><span>preserves the record.</span></h2>
        <div className="signature-story"><p>Your client opens a secure invitation, reviews the exact PDF version and confirms their signature. You keep the signed document, signer details and timestamp.</p><ol>{['Sent', 'Viewed', 'Started', 'Signed'].map((step, i) => <li key={step}><span>{i === 3 ? <Check size={18} /> : `0${i + 1}`}</span>{step}</li>)}</ol></div>
        <a href="/workspace" className="primary">Open workspace <ArrowUpRight size={18} /></a>
        <p className="signature-limit">Electronic signing based on a private email link. No certified digital signature.</p>
      </div></section>
    </main>
    <footer className="landing-footer"><div className="wrap landing-wrap"><Brand /><span>Legal matter management & electronic signing</span><a href="/workspace">Open workspace <ArrowUpRight size={16} /></a></div></footer>
  </div>
}

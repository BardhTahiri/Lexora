import { useRef, useState, type FormEvent } from 'react'
import { useMutation } from '@tanstack/react-query'
import { ArrowRight, Eye, EyeOff, LockKeyhole, FileCheck2, Check, LoaderCircle } from 'lucide-react'
import { api, ApiError, type Admin } from '../api'
import { Brand } from '../components/Brand'

export function SignIn({ onSuccess }: { onSuccess: (admin: Admin) => void }) {
  const [visible, setVisible] = useState(false)
  const submitting = useRef(false)
  const login = useMutation({
    mutationFn: ({ email, password }: { email: string; password: string }) => api.login(email, password),
    onSuccess,
    onSettled: () => { submitting.current = false },
  })
  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (submitting.current) return
    const form = new FormData(event.currentTarget)
    submitting.current = true
    login.mutate({ email: String(form.get('email')).trim(), password: String(form.get('password')) })
  }
  const status = login.error instanceof ApiError ? login.error.status : undefined
  const error = status === 401 ? 'Sign-in failed. Check your email and password, or try again later.'
    : status === 429 ? 'Too many attempts. Try again in a minute.' : 'We couldn’t reach your workspace. Please try again.'

  return <main className="signin">
    <section className="signin-form">
      <Brand />
      <a href="/" className="auth-home">Back to Lexora</a>
      <div className="signin-inner">
        <div className="small-heading"><span className="gold-rule" /> Admin workspace</div>
        <h1>Welcome back.</h1>
        <p>Sign in to your legal matter workspace.</p>
        <form onSubmit={submit} aria-busy={login.isPending}>
          <label htmlFor="email">Email address</label>
          <input id="email" name="email" type="email" autoComplete="username" required maxLength={254} placeholder="name@firm.example" />
          <label htmlFor="password">Password</label>
          <div className="input-wrap">
            <input id="password" name="password" type={visible ? 'text' : 'password'} autoComplete="current-password" required maxLength={256} />
            <button className="icon-button" type="button" aria-label={visible ? 'Hide password' : 'Show password'} onClick={() => setVisible(!visible)}>
              {visible ? <EyeOff size={18} /> : <Eye size={18} />}
            </button>
          </div>
          {login.isError && <p className="error" role="alert">{error}</p>}
          <button className="primary signin-submit" disabled={login.isPending}>
            {login.isPending ? 'Signing in…' : 'Sign in'}
            {login.isPending ? <LoaderCircle className="spin" size={17} aria-hidden="true" />
              : <ArrowRight size={17} aria-hidden="true" />}
          </button>
        </form>
        <span className="sr-only" role="status">{login.isPending ? 'Signing in…' : ''}</span>
      </div>
      <div className="signin-foot"><LockKeyhole size={14} /> Private administrator access</div>
    </section>
    <section className="signin-art" aria-label="Your legal workspace"><div className="auth-art-inner"><p>Connected by the matter.</p><h2>The details.<br />The documents.<br />The next step.</h2><div className="auth-file"><FileCheck2 size={32} /><strong>One place for the whole file.</strong><span><Check size={16} /> Matters, documents and signatures</span></div></div></section>
  </main>
}

import { StrictMode, useState } from 'react'
import type { FormEvent } from 'react'
import { createRoot } from 'react-dom/client'
import { register, signIn } from './authApi'
import type { Session } from './authApi'
import './index.css'

const primary = 'rounded-lg bg-slate-900 px-4 py-2.5 text-sm font-semibold text-white hover:bg-slate-700 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-slate-900 disabled:opacity-60'
const secondary = 'rounded-sm text-sm font-semibold text-slate-800 underline underline-offset-4 hover:text-slate-600 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-slate-900 disabled:opacity-60'
const input = 'mt-1.5 w-full rounded-lg border border-slate-400 bg-white px-3 py-2.5 text-base text-slate-900 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-slate-900'

function AuthForm({ onSignIn }: { onSignIn: (session: Session) => void }) {
  const [creating, setCreating] = useState(false)
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy) return
    setBusy(true)
    setError('')
    setNotice('')
    const credentials = { email: email.trim(), password }
    setPassword('')
    try {
      if (creating) {
        await register(credentials)
        setCreating(false)
        setNotice('Continue by signing in with this email.')
      } else {
        onSignIn(await signIn(credentials))
      }
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Something went wrong. Please try again.')
    } finally {
      setBusy(false)
    }
  }

  function toggleMode() {
    setCreating(!creating)
    setPassword('')
    setError('')
    setNotice('')
  }

  return (
    <>
      <h1 className="text-3xl font-semibold tracking-tight">{creating ? 'Create an account' : 'Sign in'}</h1>
      <p className="mt-2 text-sm leading-relaxed text-slate-600">A place to collect your work, projects, and accomplishments before turning them into a resume.</p>
      <form className="mt-6" onSubmit={submit}>
        <fieldset className="m-0 grid min-w-0 gap-4 border-0 p-0" disabled={busy}>
          <div>
            <label htmlFor="email" className="text-sm font-medium">Email</label>
            <input className={input} id="email" name="email" type="email" autoComplete="username" required value={email} onChange={(event) => setEmail(event.target.value)} />
          </div>
          <div>
            <label htmlFor="password" className="text-sm font-medium">Password</label>
            <input className={input} id="password" name="password" type="password" autoComplete={creating ? 'new-password' : 'current-password'} required value={password} onChange={(event) => setPassword(event.target.value)} />
          </div>
          <div role="alert" className={error ? 'text-sm text-red-700' : 'sr-only'}>{error}</div>
          <div role="status" className={notice ? 'text-sm text-slate-700' : 'sr-only'}>{notice}</div>
          <button type="submit" className={primary}>
            {busy ? (creating ? 'Creating account…' : 'Signing in…') : (creating ? 'Create account' : 'Sign in')}
          </button>
        </fieldset>
      </form>
      <p className="mt-5 flex flex-wrap gap-x-2 text-sm text-slate-600">
        {creating ? 'Already have an account?' : 'New here?'}
        <button type="button" className={secondary} disabled={busy} onClick={toggleMode}>{creating ? 'Sign in' : 'Create an account'}</button>
      </p>
    </>
  )
}

function App() {
  const [session, setSession] = useState<Session | null>(null)

  return (
    <main className="grid min-h-dvh place-items-center bg-slate-50 px-4 py-10 text-slate-900">
      <section className="w-full max-w-md rounded-2xl border border-slate-200 bg-white p-6 shadow-sm sm:p-8">
        <p className="mb-3 text-xs font-semibold tracking-widest text-slate-600 uppercase">Resume workspace</p>
        {session ? (
          <>
            <h1 className="text-3xl font-semibold tracking-tight">Your workspace</h1>
            <p className="mt-2 text-sm break-all text-slate-600" role="status">Signed in as {session.email}.</p>
            <p className="mt-5 text-sm leading-relaxed text-slate-600">This is where you’ll collect your experiences. The workspace isn’t ready for entries yet.</p>
            <button type="button" className={`${secondary} mt-6`} onClick={() => setSession(null)}>Sign out</button>
          </>
        ) : (
          <AuthForm onSignIn={setSession} />
        )}
      </section>
    </main>
  )
}

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>,
)

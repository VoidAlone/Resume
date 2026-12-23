import { StrictMode, useEffect, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { createRoot } from 'react-dom/client'
import { register, signIn } from './authApi'
import type { Session } from './authApi'
import { deleteNote, listNotes, saveNote } from './workNotesApi'
import type { WorkNote } from './workNotesApi'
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

const maxNoteLength = 20_000

function Workspace({ session, onSignOut }: { session: Session; onSignOut: () => void }) {
  const [notes, setNotes] = useState<WorkNote[] | null>(null)
  const [loadError, setLoadError] = useState('')
  const [loadAttempt, setLoadAttempt] = useState(0)
  const [draft, setDraft] = useState('')
  const [editing, setEditing] = useState<WorkNote | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const editor = useRef<HTMLTextAreaElement>(null)
  const text = editing?.text ?? draft

  useEffect(() => {
    const controller = new AbortController()
    listNotes(session.accessToken, controller.signal).then(
      (result) => { if (!controller.signal.aborted) setNotes(result) },
      (cause: Error) => { if (!controller.signal.aborted) setLoadError(cause.message) },
    )
    return () => controller.abort()
  }, [session.accessToken, loadAttempt])

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy || notes === null || !text.trim()) return
    setBusy(true)
    setError('')
    setNotice(editing ? 'Saving changes…' : 'Saving note…')
    try {
      const saved = await saveNote(session.accessToken, text, editing?.id)
      setNotes(editing ? notes.map((note) => note.id === saved.id ? saved : note) : [saved, ...notes])
      if (editing) setEditing(null)
      else setDraft('')
      setNotice(editing ? 'Changes saved.' : 'Note saved.')
    } catch (cause) {
      setNotice('')
      setError(cause instanceof Error ? cause.message : 'Could not save the note. Please try again.')
    } finally {
      setBusy(false)
    }
  }

  function edit(note: WorkNote | null) {
    setEditing(note)
    setError('')
    setNotice('')
    editor.current?.focus()
  }

  function signOut() {
    const changedNote = editing && editing.text !== notes?.find((note) => note.id === editing.id)?.text
    if ((draft.trim() || changedNote) && !window.confirm('Sign out and discard your unsaved text?')) return
    onSignOut()
  }

  async function remove(note: WorkNote) {
    if (busy || notes === null || !window.confirm('Delete this work note? This cannot be undone.')) return
    setBusy(true)
    setError('')
    setNotice('Deleting note…')
    try {
      await deleteNote(session.accessToken, note.id)
      setNotes(notes.filter(({ id }) => id !== note.id))
      if (editing?.id === note.id) setEditing(null)
      setNotice('Note deleted.')
    } catch (cause) {
      setNotice('')
      setError(cause instanceof Error ? cause.message : 'Could not delete the note. Please try again.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <>
      <header className="flex flex-wrap items-start justify-between gap-3">
        <div className="min-w-0">
          <h1 className="text-3xl font-semibold tracking-tight">Work notes</h1>
          <p className="mt-2 text-sm break-all text-slate-600">Signed in as {session.email}.</p>
        </div>
        <button type="button" className={secondary} disabled={busy} onClick={signOut}>Sign out</button>
      </header>
      <form className="mt-6" onSubmit={submit}>
        <label htmlFor="work-note" className="font-semibold">{editing ? 'Edit note' : 'New note'}</label>
        <p id="work-note-hint" className="mt-1 text-sm text-slate-600">Jot down work, projects, or wins as you remember them. Rough notes are fine.</p>
        <textarea
          className={`${input} block min-h-40 resize-y`}
          id="work-note"
          ref={editor}
          aria-describedby="work-note-hint work-note-length"
          maxLength={maxNoteLength}
          readOnly={busy}
          required
          value={text}
          onChange={(event) => {
            const value = event.target.value
            if (editing) setEditing({ ...editing, text: value })
            else setDraft(value)
          }}
        />
        <p id="work-note-length" className="mt-1 text-right text-xs text-slate-600">{text.length.toLocaleString()} / 20,000 characters</p>
        <div className="mt-3 flex flex-wrap items-center gap-4">
          <button type="submit" className={primary} disabled={busy || notes === null || !text.trim()}>{editing ? 'Save changes' : 'Save note'}</button>
          {editing && <button type="button" className={secondary} disabled={busy} onClick={() => edit(null)}>Cancel edit</button>}
        </div>
      </form>
      <p role="alert" className={error ? 'mt-3 text-sm text-red-700' : 'sr-only'}>{error}</p>
      <p role="status" className={notice ? 'mt-3 text-sm text-slate-700' : 'sr-only'}>{notice}</p>
      <section className="mt-8 border-t border-slate-200 pt-5" aria-labelledby="saved-notes">
        <h2 id="saved-notes" className="text-lg font-semibold">Saved notes</h2>
        <p role="alert" className={loadError ? 'mt-2 text-sm text-red-700' : 'sr-only'}>{loadError}</p>
        {loadError ? (
          <button type="button" className={`${secondary} mt-2`} onClick={() => {
            setLoadError('')
            setLoadAttempt((attempt) => attempt + 1)
          }}>Retry loading notes</button>
        ) : notes === null ? (
          <p role="status" className="mt-2 text-sm text-slate-600">Loading notes…</p>
        ) : notes.length === 0 ? (
          <p className="mt-2 text-sm text-slate-600">No notes yet. Add your first one above.</p>
        ) : (
          <ul className="mt-3 grid gap-3">
            {notes.map((note) => (
              <li key={note.id} className="min-w-0 rounded-lg border border-slate-200 p-4">
                <p className="whitespace-pre-wrap wrap-anywhere text-sm leading-relaxed">{note.text}</p>
                <div className="mt-3 flex gap-4">
                  <button type="button" className={secondary} disabled={busy || editing !== null} onClick={() => edit(note)}>Edit<span className="sr-only"> note: {note.text.trim().slice(0, 60)}</span></button>
                  <button type="button" className={secondary} disabled={busy} onClick={() => remove(note)}>Delete<span className="sr-only"> note: {note.text.trim().slice(0, 60)}</span></button>
                </div>
              </li>
            ))}
          </ul>
        )}
      </section>
    </>
  )
}

function App() {
  const [session, setSession] = useState<Session | null>(null)

  return (
    <main className="grid min-h-dvh place-items-center bg-slate-50 px-4 py-10 text-slate-900">
      <section className={`w-full ${session ? 'max-w-2xl self-start' : 'max-w-md'} rounded-2xl border border-slate-200 bg-white p-6 shadow-sm sm:p-8`}>
        <p className="mb-3 text-xs font-semibold tracking-widest text-slate-600 uppercase">Resume workspace</p>
        {session ? (
          <Workspace session={session} onSignOut={() => setSession(null)} />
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

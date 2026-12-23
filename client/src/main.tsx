import { StrictMode, useEffect, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { createRoot } from 'react-dom/client'
import { endSession, loadSession, register, signIn } from './authApi'
import type { Session } from './authApi'
import { input, primary, secondary } from './formStyles'
import { ExperienceRenderEditor } from './ExperienceRenderEditor'
import { NoteBulletEditor } from './NoteBulletEditor'
import { ResumeDownload } from './ResumeDownload'
import { listExperiences, saveExperience } from './experiencesApi'
import type { Experience, ExperienceFields } from './experiencesApi'
import { deleteNote, listNotes, saveNote } from './workNotesApi'
import type { WorkNote } from './workNotesApi'
import './index.css'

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
const emptyExperience: ExperienceFields = { title: '', organization: '', description: null, start: null, end: null }

type Editor =
  | { kind: 'note'; id?: number; title: string | null; text: string }
  | { kind: 'experience'; id?: number; fields: ExperienceFields }

function useEntries<T>(load: (signal: AbortSignal) => Promise<T[]>) {
  const [entries, setEntries] = useState<T[] | null>(null)
  const [error, setError] = useState('')
  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    load(controller.signal).then(
      (result) => { if (!controller.signal.aborted) setEntries(result) },
      (cause: Error) => { if (!controller.signal.aborted) setError(cause.message) },
    )
    return () => controller.abort()
  }, [load, attempt])

  return { entries, setEntries, error, retry: () => { setError(''); setAttempt((value) => value + 1) } }
}

function Workspace({ session, onSignOut }: { session: Session; onSignOut: () => void }) {
  const notes = useEntries(listNotes)
  const experiences = useEntries(listExperiences)
  const [editor, setEditor] = useState<Editor | null>(null)
  const [original, setOriginal] = useState<Editor | null>(null)
  const [bulletNote, setBulletNote] = useState<WorkNote | null>(null)
  const [renderExperience, setRenderExperience] = useState<Experience | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const addMenu = useRef<HTMLDetailsElement>(null)
  const dirty = JSON.stringify(editor) !== JSON.stringify(original)
  const canSave = editor?.kind === 'note'
    ? notes.entries !== null && Boolean(editor.text.trim())
    : editor?.kind === 'experience' && experiences.entries !== null
      && Boolean(editor.fields.title?.trim() && editor.fields.organization?.trim())

  function open(next: Editor | null) {
    if (busy || (dirty && !window.confirm('Discard your unsaved changes?'))) return
    if (addMenu.current) addMenu.current.open = false
    setEditor(next)
    setOriginal(next)
    setError('')
    setNotice('')
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy || !editor || !canSave) return
    setBusy(true)
    setError('')
    setNotice('Saving…')
    try {
      if (editor.kind === 'note') {
        const saved = await saveNote(editor.title, editor.text, editor.id)
        notes.setEntries((current) => editor.id === undefined
          ? [saved, ...current!]
          : current!.map((note) => note.id === saved.id ? saved : note))
      } else {
        const saved = await saveExperience(editor.fields, editor.id)
        experiences.setEntries((current) => editor.id === undefined
          ? [...current!, saved]
          : current!.map((experience) => experience.id === saved.id ? saved : experience))
      }
      setEditor(null)
      setOriginal(null)
      setNotice(editor.kind === 'note' ? 'Note saved.' : 'Experience saved.')
    } catch (cause) {
      setNotice('')
      setError(cause instanceof Error ? cause.message : 'Could not save. Please try again.')
    } finally {
      setBusy(false)
    }
  }

  async function signOut() {
    if (busy || (dirty && !window.confirm('Sign out and discard your unsaved changes?'))) return
    setBusy(true)
    setError('')
    setNotice('')
    try {
      await endSession()
      onSignOut()
    } catch {
      setError('Could not sign out. Please try again.')
      setBusy(false)
    }
  }

  async function remove(note: WorkNote) {
    if (busy || !window.confirm('Delete this work note? This cannot be undone.')) return
    setBusy(true)
    setError('')
    setNotice('Deleting note…')
    try {
      await deleteNote(note.id)
      notes.setEntries((current) => current!.filter(({ id }) => id !== note.id))
      if (editor?.kind === 'note' && editor.id === note.id) {
        setEditor(null)
        setOriginal(null)
      }
      setNotice('Note deleted.')
    } catch (cause) {
      setNotice('')
      setError(cause instanceof Error ? cause.message : 'Could not delete the note. Please try again.')
    } finally {
      setBusy(false)
    }
  }

  if (bulletNote) {
    return <NoteBulletEditor key={bulletNote.id} note={bulletNote} onClose={() => setBulletNote(null)} />
  }

  if (renderExperience) {
    const { id } = renderExperience
    return <ExperienceRenderEditor
      key={id}
      experience={renderExperience}
      onClose={() => setRenderExperience(null)}
      onSaved={(hasApprovedRender) => experiences.setEntries((current) =>
        current?.map((experience) => experience.id === id ? { ...experience, hasApprovedRender } : experience) ?? null)}
    />
  }

  return (
    <>
      <header className="flex flex-wrap items-start justify-between gap-3">
        <div className="min-w-0">
          <h1 className="text-3xl font-semibold tracking-tight">Notes &amp; experience</h1>
          <p className="mt-2 text-sm break-all text-slate-600">Signed in as {session.email}.</p>
        </div>
        <button type="button" className={secondary} disabled={busy} onClick={signOut}>Sign out</button>
      </header>
      <details ref={addMenu} className="relative mt-5 w-fit">
        <summary className={`${primary} cursor-pointer list-none`}>+ Add</summary>
        <div className="absolute z-10 mt-1 grid w-40 gap-1 rounded-lg border border-slate-200 bg-white p-1 shadow-md">
          <button type="button" className="rounded px-3 py-2 text-left text-sm hover:bg-slate-100" disabled={busy} onClick={() => open({ kind: 'note', title: null, text: '' })}>Quick note</button>
          <button type="button" className="rounded px-3 py-2 text-left text-sm hover:bg-slate-100" disabled={busy} onClick={() => open({ kind: 'experience', fields: emptyExperience })}>Experience</button>
        </div>
      </details>
      {editor && (
        <form className="mt-5 rounded-lg border border-slate-200 p-4 sm:p-5" key={`${editor.kind}-${editor.id ?? 'new'}`} onSubmit={submit}>
          <h2 className="font-semibold">{editor.id === undefined ? 'New' : 'Edit'} {editor.kind === 'note' ? 'quick note' : 'experience'}</h2>
          <fieldset className="mt-3 grid min-w-0 gap-3" disabled={busy}>
            {editor.kind === 'note' ? (
              <>
                <label className="text-sm font-medium">
                  Title (optional)
                  <input className={input} autoFocus={editor.id !== undefined} maxLength={200} value={editor.title ?? ''} onChange={(event) => setEditor({ ...editor, title: event.target.value || null })} />
                </label>
                <label className="text-sm font-medium">
                  Raw note
                  <textarea
                    className={`${input} block min-h-32 resize-y`}
                    autoFocus={editor.id === undefined}
                    aria-describedby="work-note-hint work-note-length"
                    maxLength={maxNoteLength}
                    placeholder="Jot down dates, what you did, tools or links, and any results you can measure."
                    required
                    value={editor.text}
                    onChange={(event) => setEditor({ ...editor, text: event.target.value })}
                  />
                </label>
                <p id="work-note-hint" className="text-sm text-slate-600">Rough notes are fine. Raw text and titles stay out of exports; only bullets you approve can appear.</p>
                <p id="work-note-length" className="text-right text-xs text-slate-600">{editor.text.length.toLocaleString()} / 20,000 characters</p>
              </>
            ) : (
              <ExperienceInputs fields={editor.fields} onChange={(fields) => setEditor({ ...editor, fields })} />
            )}
            <div className="flex flex-wrap items-center gap-4">
              <button type="submit" className={primary} disabled={!canSave}>{editor.id !== undefined ? 'Save changes' : editor.kind === 'note' ? 'Save note' : 'Save experience'}</button>
              <button type="button" className={secondary} onClick={() => open(null)}>Cancel</button>
            </div>
          </fieldset>
        </form>
      )}
      <p role="alert" className={error ? 'mt-3 text-sm text-red-700' : 'sr-only'}>{error}</p>
      <p role="status" className={notice ? 'mt-3 text-sm text-slate-700' : 'sr-only'}>{notice}</p>
      <div className="mt-6 grid gap-6 border-t border-slate-200 pt-5 sm:grid-cols-2">
        <section className="min-w-0" aria-labelledby="saved-notes">
          <h2 id="saved-notes" className="text-lg font-semibold">Quick notes</h2>
          <p className="mt-1 text-sm text-slate-600">Private scratch space for drafting bullets.</p>
          {notes.error ? (
            <>
              <p role="alert" className="mt-2 text-sm text-red-700">{notes.error}</p>
              <button type="button" className={`${secondary} mt-2`} onClick={notes.retry}>Retry loading notes</button>
            </>
          ) : notes.entries === null ? (
            <p role="status" className="mt-2 text-sm text-slate-600">Loading notes…</p>
          ) : notes.entries.length === 0 ? (
            <p className="mt-2 text-sm text-slate-600">No quick notes yet.</p>
          ) : (
            <ul className="mt-3 grid gap-3">
              {notes.entries.map((note) => {
                const label = note.title || note.text.trim().slice(0, 60)
                return (
                  <li key={note.id} className="min-w-0 rounded-lg border border-slate-200 p-4">
                    {note.title && <h3 className="mb-1 text-sm font-semibold wrap-anywhere">{note.title}</h3>}
                    <p className="line-clamp-3 whitespace-pre-wrap wrap-anywhere text-sm leading-relaxed">{note.text}</p>
                    <div className="mt-3 flex flex-wrap gap-x-4 gap-y-2">
                      <button type="button" className={secondary} disabled={busy} onClick={() => setBulletNote(note)}>Draft bullets<span className="sr-only"> for note: {label}</span></button>
                      <button type="button" className={secondary} disabled={busy || (editor?.kind === 'note' && editor.id === note.id)} onClick={() => open({ kind: 'note', ...note })}>Edit<span className="sr-only"> note: {label}</span></button>
                      <button type="button" className={secondary} disabled={busy} onClick={() => remove(note)}>Delete<span className="sr-only"> note: {label}</span></button>
                    </div>
                  </li>
                )
              })}
            </ul>
          )}
        </section>
        <section className="min-w-0" aria-labelledby="saved-experiences">
          <h2 id="saved-experiences" className="text-lg font-semibold">Experience</h2>
          <p className="mt-1 text-sm text-slate-600">Use saved experience as source material for resume items you review and approve.</p>
          {experiences.error ? (
            <>
              <p role="alert" className="mt-2 text-sm text-red-700">{experiences.error}</p>
              <button type="button" className={`${secondary} mt-2`} onClick={experiences.retry}>Retry loading experience</button>
            </>
          ) : experiences.entries === null ? (
            <p role="status" className="mt-2 text-sm text-slate-600">Loading experience…</p>
          ) : experiences.entries.length === 0 ? (
            <p className="mt-2 text-sm text-slate-600">No experience entries yet.</p>
          ) : (
            <ul className="mt-3 grid gap-3">
              {experiences.entries.map((experience) => (
                <li key={experience.id} className="min-w-0 rounded-lg border border-slate-200 p-4">
                  <h3 className="text-sm font-semibold wrap-anywhere">{experience.title || 'Untitled experience'}</h3>
                  {experience.organization && <p className="mt-1 text-sm text-slate-600 wrap-anywhere">{experience.organization}</p>}
                  {(experience.start || experience.end) && <p className="mt-1 text-xs text-slate-600">{[experience.start, experience.end].filter(Boolean).join(' – ')}</p>}
                  <p className="mt-2 text-xs font-medium text-slate-700">{experience.hasApprovedRender ? 'Approved for export' : 'Needs review'}</p>
                  <div className="mt-3 flex flex-wrap gap-x-4 gap-y-2">
                    <button type="button" className={secondary} disabled={busy} onClick={() => setRenderExperience(experience)}>
                      {experience.hasApprovedRender ? 'Open resume item' : 'Draft resume item'}<span className="sr-only"> for {experience.title || 'Untitled experience'}</span>
                    </button>
                    <button type="button" className={secondary} disabled={busy || (editor?.kind === 'experience' && editor.id === experience.id)} onClick={() => open({ kind: 'experience', id: experience.id, fields: experience })}>
                      Edit<span className="sr-only"> experience: {experience.title || 'Untitled experience'}</span>
                    </button>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </section>
      </div>
      <ResumeDownload disabled={busy} />
    </>
  )
}

function ExperienceInputs({ fields, onChange }: { fields: ExperienceFields; onChange: (fields: ExperienceFields) => void }) {
  function change(field: keyof ExperienceFields, value: string) {
    onChange({ ...fields, [field]: value || (field === 'title' || field === 'organization' ? '' : null) })
  }
  return (
    <>
      <p className="text-sm text-slate-600">This is source material. Only a separately approved resume item can appear in exports.</p>
      <div className="grid gap-3 sm:grid-cols-2">
        <label className="text-sm font-medium">Role or title
          <input className={input} autoFocus required maxLength={200} value={fields.title ?? ''} onChange={(event) => change('title', event.target.value)} />
        </label>
        <label className="text-sm font-medium">Organization
          <input className={input} required maxLength={200} value={fields.organization ?? ''} onChange={(event) => change('organization', event.target.value)} />
        </label>
        <label className="min-w-0 text-sm font-medium">Start date (optional)
          <input className={input} type="date" max={fields.end ?? undefined} value={fields.start ?? ''} onChange={(event) => change('start', event.target.value)} />
        </label>
        <label className="min-w-0 text-sm font-medium">End date (optional)
          <input className={input} type="date" min={fields.start ?? undefined} value={fields.end ?? ''} onChange={(event) => change('end', event.target.value)} />
        </label>
      </div>
      <label className="text-sm font-medium">Description (optional)
        <textarea className={`${input} block resize-y`} rows={3} maxLength={10_000} value={fields.description ?? ''} onChange={(event) => change('description', event.target.value)} />
      </label>
    </>
  )
}

function App() {
  const [session, setSession] = useState<Session | null | undefined>(undefined)
  const [sessionError, setSessionError] = useState(false)
  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    loadSession(controller.signal).then(
      (current) => { if (!controller.signal.aborted) setSession(current) },
      () => { if (!controller.signal.aborted) setSessionError(true) },
    )
    return () => controller.abort()
  }, [attempt])

  return (
    <main className="grid min-h-dvh place-items-center bg-slate-50 px-4 py-10 text-slate-900">
      <section className={`w-full ${session ? 'max-w-4xl self-start' : 'max-w-md'} rounded-2xl border border-slate-200 bg-white p-6 shadow-sm sm:p-8`}>
        <p className="mb-3 text-xs font-semibold tracking-widest text-slate-600 uppercase">Resume workspace</p>
        {sessionError ? (
          <>
            <p role="alert" className="mb-3 text-sm text-red-700">Could not check your session. Make sure the API is running and try again.</p>
            <button type="button" className={primary} onClick={() => { setSessionError(false); setAttempt((value) => value + 1) }}>Retry</button>
          </>
        ) : session === undefined ? (
          <p role="status" className="text-sm text-slate-600">Checking session…</p>
        ) : session ? (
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

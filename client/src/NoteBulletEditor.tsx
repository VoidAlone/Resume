import { useEffect, useRef, useState } from 'react'
import { getBullets, removeApproval, saveBullets, suggestBullets } from './bulletFlowApi'
import type { BulletSuggestions, NoteBullets } from './bulletFlowApi'
import { input, primary, secondary } from './formStyles'
import { ResumeDownload } from './ResumeDownload'
import type { WorkNote } from './workNotesApi'

const maxBullets = 6
const maxBulletLength = 500
const normalizeBullet = (text: string) => text.replace(/\s+/g, ' ').toLowerCase()

export function NoteBulletEditor({ note, onClose }: { note: WorkNote; onClose: () => void }) {
  const [saved, setSaved] = useState<NoteBullets | null>(null)
  const [draft, setDraft] = useState('')
  const [loadAttempt, setLoadAttempt] = useState(0)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [busy, setBusy] = useState(false)
  const [suggestions, setSuggestions] = useState<BulletSuggestions | null>(null)
  const [suggestionError, setSuggestionError] = useState('')
  const [suggesting, setSuggesting] = useState(false)
  const suggestionRequest = useRef<AbortController | null>(null)
  const bullets = draft.split('\n').map((line) => line.trim()).filter(Boolean)
  const validation = bullets.length > maxBullets
    ? `Use at most ${maxBullets} bullets.`
    : bullets.some((bullet) => bullet.length > maxBulletLength)
      ? `Keep each bullet to ${maxBulletLength} characters or fewer.`
      : ''
  const dirty = saved !== null && draft !== saved.draft.join('\n')

  useEffect(() => {
    const controller = new AbortController()
    getBullets(note.id, controller.signal).then(
      (result) => {
        if (controller.signal.aborted) return
        setSaved(result)
        setDraft(result.draft.join('\n'))
      },
      (cause: Error) => { if (!controller.signal.aborted) setError(cause.message) },
    )
    return () => controller.abort()
  }, [note.id, loadAttempt])

  useEffect(() => () => {
    suggestionRequest.current?.abort()
    suggestionRequest.current = null
  }, [])

  async function generateSuggestions() {
    if (suggestionRequest.current) return
    const controller = new AbortController()
    suggestionRequest.current = controller
    setSuggestionError('')
    setSuggesting(true)
    try {
      const result = await suggestBullets(note.id, controller.signal)
      if (!controller.signal.aborted) setSuggestions(result)
    } catch (cause) {
      if (!controller.signal.aborted) {
        setSuggestionError(cause instanceof Error ? cause.message : 'Could not suggest bullets. Please try again.')
      }
    } finally {
      if (!controller.signal.aborted) {
        suggestionRequest.current = null
        setSuggesting(false)
      }
    }
  }

  function cannotAdd(text: string) {
    if (bullets.some((bullet) => normalizeBullet(bullet) === normalizeBullet(text))) return 'Already in draft'
    if (text.length > maxBulletLength || /[\r\n]/.test(text)) return `Suggestion must fit on one line within ${maxBulletLength} characters.`
    if (bullets.length >= maxBullets) return 'Draft has reached the bullet limit.'
    if (validation) return 'Fix the draft validation error before adding a suggestion.'
    return ''
  }

  function addSuggestion(text: string) {
    if (busy || cannotAdd(text)) return
    setDraft((current) => current + (current && !current.endsWith('\n') ? '\n' : '') + text)
    setNotice('Suggestion added to draft. Changes are not saved.')
  }

  function close() {
    if (!dirty || window.confirm('Go back and discard your unsaved bullet edits?')) onClose()
  }

  async function update(action: 'draft' | 'approve' | 'remove') {
    if (busy || saved === null || (action !== 'remove' && validation) || (action === 'approve' && !bullets.length)) return
    setError('')
    setNotice('')
    setBusy(true)
    try {
      const result = action === 'remove'
        ? await removeApproval(note.id)
        : await saveBullets(note.id, bullets, action === 'approve')
      setSaved(result)
      if (action !== 'remove') setDraft(result.draft.join('\n'))
      setNotice(action === 'remove' ? 'Approval removed.' : action === 'approve' ? 'Bullets approved and draft saved.' : 'Draft saved.')
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Could not update the bullets. Please try again.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <>
      <button type="button" className={secondary} onClick={close} disabled={busy}>Back to notes &amp; experience</button>
      <h1 className="mt-4 text-3xl font-semibold tracking-tight">Draft bullets</h1>
      <section className="mt-5 rounded-lg border border-slate-200 bg-slate-50 p-4" aria-labelledby="source-note">
        <h2 id="source-note" className="text-sm font-semibold">Original work note</h2>
        {note.title && <p className="mt-2 text-sm font-semibold wrap-anywhere">{note.title}</p>}
        <p className="mt-2 whitespace-pre-wrap wrap-anywhere text-sm leading-relaxed">{note.text}</p>
      </section>
      {saved && (
        <section className="mt-5" aria-labelledby="bullet-draft-label">
          <label htmlFor="bullet-draft" id="bullet-draft-label" className="font-semibold">Bullet draft</label>
          <p id="bullet-draft-hint" className="mt-1 text-sm text-slate-600">
            Write one bullet per line, up to {maxBullets} bullets and {maxBulletLength} characters each. Blank lines are ignored.
          </p>
          <textarea
            id="bullet-draft"
            className={`${input} block min-h-40 resize-y`}
            value={draft}
            readOnly={busy}
            aria-describedby="bullet-draft-hint bullet-draft-state"
            aria-invalid={Boolean(validation)}
            onChange={(event) => {
              setDraft(event.target.value)
              setNotice('')
            }}
          />
          <p id="bullet-draft-state" className={`mt-1 text-sm ${validation ? 'text-red-700' : 'text-slate-600'}`}>
            {validation || (dirty ? 'Unsaved changes' : saved.draft.length ? 'Showing saved draft' : 'No saved bullets in the draft')}
          </p>
          <div className="mt-3 flex flex-wrap items-center gap-4">
            <button type="button" className={secondary} disabled={busy || Boolean(validation) || !dirty} onClick={() => update('draft')}>Save draft</button>
            <button type="button" className={primary} disabled={busy || Boolean(validation) || !bullets.length} onClick={() => update('approve')}>Approve bullets</button>
          </div>
        </section>
      )}
      {error && <p role="alert" className="mt-3 text-sm text-red-700">{error}</p>}
      {!saved && (error
        ? <button type="button" className={`${secondary} mt-2`} onClick={() => {
          setError('')
          setLoadAttempt((attempt) => attempt + 1)
        }}>Retry loading bullets</button>
        : <p role="status" className="mt-3 text-sm text-slate-600">Loading bullets…</p>)}
      <p role="status" className={busy || notice ? 'mt-3 text-sm text-slate-700' : 'sr-only'}>{busy ? 'Updating bullets…' : notice}</p>
      {saved && (
        <section className="mt-6 border-t border-slate-200 pt-5" aria-labelledby="bullet-suggestions">
          <h2 id="bullet-suggestions" className="font-semibold">Bullet suggestions</h2>
          <p className="mt-1 text-sm text-slate-600">Only this note is sent to local Ollama. Review each suggestion against its source before adding it to your draft.</p>
          <button type="button" className={`${secondary} mt-3`} disabled={suggesting} onClick={generateSuggestions}>
            {suggestionError ? 'Retry suggestions' : 'Suggest bullets'}
          </button>
          {suggesting && <p role="status" className="mt-2 text-sm text-slate-600">Generating suggestions…</p>}
          {suggestionError && <p role="alert" className="mt-2 text-sm text-red-700">{suggestionError}</p>}
          {suggestions && (
            <>
              {suggestions.suggestions.length ? (
                <ul className="mt-3 space-y-3">
                  {suggestions.suggestions.map(({ text, sourceExcerpt }, i) => {
                    const bullet = text.trim()
                    const reason = cannotAdd(bullet)
                    return (
                      <li key={i} className="rounded-lg border border-slate-200 p-3 text-sm wrap-anywhere">
                        <p className="whitespace-pre-wrap font-medium">{bullet}</p>
                        <blockquote className="mt-1 whitespace-pre-wrap text-slate-600">
                          <span className="font-medium">Source excerpt: </span>{sourceExcerpt}
                        </blockquote>
                        <button type="button" className={`${secondary} mt-2`} disabled={busy || Boolean(reason)} onClick={() => addSuggestion(bullet)}>
                          Add to draft
                        </button>
                        {reason && <p className="mt-1 text-slate-600">{reason}</p>}
                      </li>
                    )
                  })}
                </ul>
              ) : <p className="mt-3 text-sm text-slate-600">No bullet suggestions were returned.</p>}
              {suggestions.questions.length > 0 && (
                <>
                  <h3 className="mt-3 text-sm font-semibold">Follow-up questions</h3>
                  <ul className="mt-1 list-disc space-y-1 pl-5 text-sm wrap-anywhere">
                    {suggestions.questions.map((question, i) => <li key={i}>{question}</li>)}
                  </ul>
                </>
              )}
            </>
          )}
        </section>
      )}
      {saved && (
        <section className="mt-6 border-t border-slate-200 pt-5" aria-labelledby="approved-bullets">
          <h2 id="approved-bullets" className="font-semibold">Approved bullets</h2>
          {saved.approved.length ? (
            <>
              <p className="mt-1 text-sm text-slate-600">Saving a draft doesn’t change this version.</p>
              <ul className="mt-2 list-disc space-y-1 pl-5 text-sm wrap-anywhere">
                {saved.approved.map((bullet, i) => <li key={i}>{bullet}</li>)}
              </ul>
              <button type="button" className={`${secondary} mt-3`} disabled={busy} onClick={() => update('remove')}>Remove approval</button>
              <ResumeDownload noteId={note.id} disabled={busy} />
            </>
          ) : (
            <p className="mt-1 text-sm text-slate-600">Approve at least one bullet to export this note.</p>
          )}
        </section>
      )}
    </>
  )
}

import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { BulletSuggestionsPanel, maxBulletLength } from './BulletSuggestionsPanel'
import { TitleSuggestionsPanel } from './TitleSuggestionsPanel'
import { loadExperienceRender, saveExperienceRender, suggestExperienceBullets, suggestExperienceTitles } from './experiencesApi'
import type { Experience, ExperienceRender, ExperienceRenderFields } from './experiencesApi'
import { input, primary, secondary } from './formStyles'

const maxBullets = 20

interface Props {
  experience: Experience
  onClose: () => void
  onSaved: (hasApprovedRender: boolean) => void
}

export function ExperienceRenderEditor(props: Props) {
  const { experience, onClose } = props
  const [saved, setSaved] = useState<ExperienceRender | null>(null)
  const [error, setError] = useState('')
  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    loadExperienceRender(experience.id, controller.signal).then(
      (result) => { if (!controller.signal.aborted) setSaved(result) },
      (cause: Error) => { if (!controller.signal.aborted) setError(cause.message) },
    )
    return () => controller.abort()
  }, [experience.id, attempt])

  if (saved) return <RenderForm {...props} initial={saved} />

  return (
    <>
      <button type="button" className={secondary} onClick={onClose}>Back to workspace</button>
      {error ? (
        <>
          <p role="alert" className="mt-3 text-sm text-red-700">{error}</p>
          <button type="button" className={`${secondary} mt-2`} onClick={() => { setError(''); setAttempt(attempt + 1) }}>Retry loading resume item</button>
        </>
      ) : <p role="status" className="mt-3 text-sm text-slate-600">Loading resume item…</p>}
    </>
  )
}

function editable(fields: ExperienceRenderFields) {
  return { ...fields, bullets: fields.bullets.join('\n') }
}

function dateRange(start: string | null, end: string | null) {
  return start && end ? `${start} – ${end}` : start ? `From ${start}` : end ? `Until ${end}` : 'No dates'
}

function RenderForm({ experience, onClose, onSaved, initial }: Props & { initial: ExperienceRender }) {
  const [saved, setSaved] = useState(initial)
  const [baseline, setBaseline] = useState(() => editable(initial.draft ?? initial.approved ?? {
    title: experience.title ?? '',
    organization: experience.organization ?? '',
    start: experience.start,
    end: experience.end,
    bullets: [],
  }))
  const [form, setForm] = useState(baseline)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const bullets = form.bullets.split('\n').map((line) => line.trim()).filter(Boolean)
  const bulletIssue = bullets.length > maxBullets
    ? `Use at most ${maxBullets} bullets.`
    : bullets.some((bullet) => bullet.length > maxBulletLength) ? `Use at most ${maxBulletLength} characters per bullet.` : ''
  const canApprove = Boolean(form.title.trim() && form.organization.trim())

  function close() {
    if (!busy && (JSON.stringify(form) === JSON.stringify(baseline) || window.confirm('Discard unsaved resume item changes?'))) onClose()
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const approve = (event.nativeEvent as SubmitEvent).submitter?.getAttribute('value') === 'approve'
    if (busy || bulletIssue || (approve && !canApprove)) return
    setBusy(true)
    setError('')
    setNotice('')
    try {
      const result = await saveExperienceRender(experience.id, {
        ...form, title: form.title.trim(), organization: form.organization.trim(), bullets,
      }, approve)
      const current = result.draft ?? result.approved
      if (current) {
        const next = editable(current)
        setForm(next)
        setBaseline(next)
      }
      setSaved(result)
      onSaved(result.approved !== null)
      setNotice(approve ? 'Resume item approved for export.' : 'Draft saved. The exported version has not changed.')
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Could not save the resume item.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <>
      <button type="button" className={secondary} disabled={busy} onClick={close}>Back to workspace</button>
      <h1 className="mt-3 text-3xl font-semibold tracking-tight">Draft resume item</h1>
      <p className="mt-2 text-sm text-slate-600">
        {saved.approved ? 'An approved version is included in exports. Saving a draft does not replace it.' : 'Needs review. Nothing from this experience is exported until you approve a version.'}
      </p>
      <div className="mt-5 grid items-start gap-5 sm:grid-cols-[minmax(0,1fr)_minmax(0,2fr)]">
        <aside className="min-w-0 rounded-lg border border-slate-200 bg-slate-50 p-4 text-sm" aria-labelledby="experience-source">
          <h2 id="experience-source" className="font-semibold">Raw experience</h2>
          <p className="mt-2 font-medium wrap-anywhere">{experience.title || 'Untitled experience'}</p>
          {experience.organization && <p className="wrap-anywhere">{experience.organization}</p>}
          <p className="mt-1 text-xs text-slate-600">{dateRange(experience.start, experience.end)}</p>
          {experience.description && <p tabIndex={0} className="mt-3 max-h-60 overflow-auto whitespace-pre-wrap wrap-anywhere">{experience.description}</p>}
        </aside>
        <form onSubmit={submit} aria-label="Resume item draft">
          <fieldset className="grid min-w-0 gap-3" disabled={busy}>
            <label className="text-sm font-medium">Role or title
              <input className={input} maxLength={200} value={form.title} onChange={(event) => setForm({ ...form, title: event.target.value })} />
            </label>
            <TitleSuggestionsPanel
              sourceDescription="Only the saved raw experience description is sent to local Ollama."
              unavailableHint={experience.description?.trim() ? undefined : 'Add and save a description on the raw experience to suggest titles.'}
              generate={(signal) => suggestExperienceTitles(experience.id, signal)}
              draft={form.title}
              busy={busy}
              onDraftChange={(title) => {
                setForm((current) => ({ ...current, title }))
                setNotice('Title replaced in draft. Changes are not saved.')
              }}
            />
            <label className="text-sm font-medium">Organization
              <input className={input} maxLength={200} value={form.organization} onChange={(event) => setForm({ ...form, organization: event.target.value })} />
            </label>
            <div className="grid gap-3 md:grid-cols-2">
              <label className="min-w-0 text-sm font-medium">Start date (optional)
                <input className={input} type="date" max={form.end ?? undefined} value={form.start ?? ''} onChange={(event) => setForm({ ...form, start: event.target.value || null })} />
              </label>
              <label className="min-w-0 text-sm font-medium">End date (optional)
                <input className={input} type="date" min={form.start ?? undefined} value={form.end ?? ''} onChange={(event) => setForm({ ...form, end: event.target.value || null })} />
              </label>
            </div>
            <label className="text-sm font-medium">Bullets (optional)
              <textarea className={`${input} block resize-y`} rows={6} aria-describedby="resume-bullet-hint" aria-invalid={Boolean(bulletIssue)} value={form.bullets} onChange={(event) => setForm({ ...form, bullets: event.target.value })} />
            </label>
            <p id="resume-bullet-hint" className="text-sm text-slate-600">One bullet per line, up to {maxBullets} bullets and {maxBulletLength} characters per bullet.</p>
            {bulletIssue && <p role="alert" className="text-sm text-red-700">{bulletIssue}</p>}
            {!canApprove && <p className="text-sm text-slate-600">Enter a title and organization to approve this item.</p>}
            <div className="flex flex-wrap items-center gap-4">
              <button type="submit" className={secondary} disabled={Boolean(bulletIssue)}>Save draft</button>
              <button type="submit" className={primary} value="approve" disabled={!canApprove || Boolean(bulletIssue)}>Approve</button>
            </div>
          </fieldset>
          {error && <p role="alert" className="mt-3 text-sm text-red-700">{error}</p>}
          <p role="status" className="mt-3 text-sm text-slate-600">{busy ? 'Saving…' : notice}</p>
          <BulletSuggestionsPanel
            sourceDescription="Only the saved raw experience description is sent to local Ollama."
            unavailableHint={experience.description?.trim() ? undefined : 'Add and save a description on the raw experience to suggest bullets.'}
            generate={(signal) => suggestExperienceBullets(experience.id, signal)}
            draft={form.bullets}
            bullets={bullets}
            maxBullets={maxBullets}
            validation={bulletIssue}
            busy={busy}
            onDraftChange={(nextDraft) => {
              setForm((current) => ({ ...current, bullets: nextDraft }))
              setNotice('Suggestion added to draft. Changes are not saved.')
            }}
          />
          {saved.approved && (
            <details className="mt-3 rounded-lg border border-slate-200 p-3 text-sm wrap-anywhere">
              <summary className="cursor-pointer font-semibold">Last approved version</summary>
              <p className="mt-2 font-medium">{saved.approved.title} — {saved.approved.organization}</p>
              <p className="mt-1 text-xs text-slate-600">{dateRange(saved.approved.start, saved.approved.end)}</p>
              {saved.approved.bullets.length > 0 && (
                <ul className="mt-2 list-disc pl-5">
                  {saved.approved.bullets.map((bullet, index) => <li key={index}>{bullet}</li>)}
                </ul>
              )}
            </details>
          )}
        </form>
      </div>
    </>
  )
}

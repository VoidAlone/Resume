import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { createContact, fetchResumeHtml, listContacts } from './bulletFlowApi'
import type { Contact } from './bulletFlowApi'
import { input, primary, secondary } from './formStyles'

export function ResumeDownload({ noteId, disabled }: { noteId?: number; disabled: boolean }) {
  const [contacts, setContacts] = useState<Contact[] | null>(null)
  const [contactId, setContactId] = useState<number>()
  const [fullName, setFullName] = useState('')
  const [email, setEmail] = useState('')
  const [loadError, setLoadError] = useState('')
  const [loadAttempt, setLoadAttempt] = useState(0)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    const controller = new AbortController()
    listContacts(controller.signal).then(
      (result) => {
        if (controller.signal.aborted) return
        setContacts(result)
        setContactId(result[0]?.id)
      },
      (cause: Error) => { if (!controller.signal.aborted) setLoadError(cause.message) },
    )
    return () => controller.abort()
  }, [loadAttempt])

  async function saveContact(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (disabled || busy || !fullName.trim()) return
    setError('')
    setBusy(true)
    try {
      const contact = await createContact(fullName.trim(), email.trim())
      setContacts([contact])
      setContactId(contact.id)
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Could not save your contact.')
    } finally {
      setBusy(false)
    }
  }

  async function download() {
    if (disabled || busy || contactId === undefined) return
    setError('')
    setBusy(true)
    try {
      const html = await fetchResumeHtml(contactId, noteId)
      const url = URL.createObjectURL(html)
      try {
        const link = document.createElement('a')
        link.href = url
        link.download = 'resume.html'
        document.body.append(link)
        link.click()
        link.remove()
      } finally {
        window.setTimeout(() => URL.revokeObjectURL(url), 1000)
      }
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Could not download the resume.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="mt-6 border-t border-slate-200 pt-5" aria-labelledby="export-resume">
      <h3 id="export-resume" className="font-semibold">Export resume</h3>
      <p className="mt-1 text-sm text-slate-600">
        {noteId === undefined
          ? 'Download approved experience items without quick-note bullets. Raw experience and drafts are not included.'
          : 'The HTML download includes approved experience items and this note’s approved bullets, not raw source text or drafts.'}
      </p>
      {loadError ? (
        <>
          <p role="alert" className="mt-2 text-sm text-red-700">{loadError}</p>
          <button type="button" className={`${secondary} mt-2`} onClick={() => {
            setLoadError('')
            setLoadAttempt((attempt) => attempt + 1)
          }}>Retry loading contacts</button>
        </>
      ) : contacts === null ? (
        <p role="status" className="mt-2 text-sm text-slate-600">Loading contacts…</p>
      ) : contacts.length === 0 ? (
        <form className="mt-3" onSubmit={saveContact}>
          <fieldset className="m-0 grid min-w-0 gap-3 border-0 p-0" disabled={disabled || busy}>
            <legend className="mb-2 text-sm text-slate-600">Add a name for your resume header.</legend>
            <label className="text-sm font-medium">
              Full name
              <input className={input} autoComplete="name" required value={fullName} onChange={(event) => setFullName(event.target.value)} />
            </label>
            <label className="text-sm font-medium">
              Email (optional)
              <input className={input} type="email" autoComplete="email" value={email} onChange={(event) => setEmail(event.target.value)} />
            </label>
            <button type="submit" className={`${primary} justify-self-start`} disabled={!fullName.trim()}>{busy ? 'Saving contact…' : 'Save contact'}</button>
          </fieldset>
        </form>
      ) : (
        <div className="mt-3">
          <label className="block text-sm font-medium">
            Resume contact
            <select className={input} value={contactId} disabled={disabled || busy} onChange={(event) => setContactId(Number(event.target.value))}>
              {contacts.map((contact) => (
                <option key={contact.id} value={contact.id}>{contact.fullName}{contact.email ? ` (${contact.email})` : ''}</option>
              ))}
            </select>
          </label>
          <button type="button" className={`${primary} mt-3`} disabled={disabled || busy} onClick={download}>{busy ? 'Preparing download…' : 'Download HTML'}</button>
        </div>
      )}
      {error && <p role="alert" className="mt-2 text-sm text-red-700">{error}</p>}
    </section>
  )
}

import { useEffect, useId, useRef, useState } from 'react'
import type { Suggestions } from './suggestionsApi'
import { secondary } from './formStyles'

interface Props {
  heading: string
  generateLabel: string
  acceptLabel: string
  sourceDescription: string
  unavailableHint?: string
  generate: (signal: AbortSignal) => Promise<Suggestions>
  acceptDisabled: boolean
  reasonToReject: (text: string) => string
  onAccept: (text: string) => void
}

export function SuggestionPanel({
  heading, generateLabel, acceptLabel, sourceDescription, unavailableHint, generate,
  acceptDisabled, reasonToReject, onAccept,
}: Props) {
  const headingId = useId()
  const [suggestions, setSuggestions] = useState<Suggestions | null>(null)
  const [error, setError] = useState('')
  const [suggesting, setSuggesting] = useState(false)
  const request = useRef<AbortController | null>(null)

  useEffect(() => () => {
    request.current?.abort()
    request.current = null
  }, [])

  async function generateSuggestions() {
    if (request.current || unavailableHint) return
    const controller = new AbortController()
    request.current = controller
    setError('')
    setSuggesting(true)
    try {
      const result = await generate(controller.signal)
      if (!controller.signal.aborted) setSuggestions(result)
    } catch (cause) {
      if (!controller.signal.aborted) {
        setError(cause instanceof Error ? cause.message : 'Could not generate suggestions. Please try again.')
      }
    } finally {
      if (!controller.signal.aborted) {
        request.current = null
        setSuggesting(false)
      }
    }
  }

  return (
    <section className="mt-6 border-t border-slate-200 pt-5" aria-labelledby={headingId}>
      <h2 id={headingId} className="font-semibold">{heading}</h2>
      <p className="mt-1 text-sm text-slate-600">{sourceDescription} Review each suggestion against its source before adding it to your draft.</p>
      <button type="button" className={`${secondary} mt-3`} disabled={suggesting || Boolean(unavailableHint)} onClick={generateSuggestions}>
        {error ? 'Retry suggestions' : generateLabel}
      </button>
      {unavailableHint && <p className="mt-2 text-sm text-slate-600">{unavailableHint}</p>}
      {suggesting && <p role="status" className="mt-2 text-sm text-slate-600">Generating suggestions…</p>}
      {error && <p role="alert" className="mt-2 text-sm text-red-700">{error}</p>}
      {suggestions && (
        <>
          {suggestions.suggestions.length ? (
            <ul className="mt-3 space-y-3">
              {suggestions.suggestions.map(({ text, sourceExcerpt }, i) => {
                const candidate = text.trim()
                const reason = reasonToReject(candidate)
                return (
                  <li key={i} className="rounded-lg border border-slate-200 p-3 text-sm wrap-anywhere">
                    <p className="whitespace-pre-wrap font-medium">{candidate}</p>
                    <blockquote className="mt-1 whitespace-pre-wrap text-slate-600">
                      <span className="font-medium">Source excerpt: </span>{sourceExcerpt}
                    </blockquote>
                    <button type="button" className={`${secondary} mt-2`} disabled={acceptDisabled || Boolean(reason)} onClick={() => {
                      if (!acceptDisabled && !reason) onAccept(candidate)
                    }}>
                      {acceptLabel}
                    </button>
                    {reason && <p className="mt-1 text-slate-600">{reason}</p>}
                  </li>
                )
              })}
            </ul>
          ) : <p className="mt-3 text-sm text-slate-600">No suggestions were returned.</p>}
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
  )
}

import { SuggestionPanel } from './SuggestionPanel'
import type { Suggestions } from './suggestionsApi'

export const maxBulletLength = 500
const normalizeBullet = (text: string) => text.replace(/\s+/g, ' ').toLowerCase()

interface Props {
  sourceDescription: string
  unavailableHint?: string
  generate: (signal: AbortSignal) => Promise<Suggestions>
  draft: string
  bullets: string[]
  maxBullets: number
  validation: string
  busy: boolean
  onDraftChange: (draft: string) => void
}

export function BulletSuggestionsPanel({
  sourceDescription, unavailableHint, generate, draft, bullets, maxBullets, validation, busy, onDraftChange,
}: Props) {
  function reasonToReject(text: string) {
    if (bullets.some((bullet) => normalizeBullet(bullet) === normalizeBullet(text))) return 'Already in draft'
    if (text.length > maxBulletLength || /[\r\n]/.test(text)) return `Suggestion must fit on one line within ${maxBulletLength} characters.`
    if (bullets.length >= maxBullets) return 'Draft has reached the bullet limit.'
    if (validation) return 'Fix the draft validation error before adding a suggestion.'
    return ''
  }

  return <SuggestionPanel
    heading="Bullet suggestions"
    generateLabel="Suggest bullets"
    acceptLabel="Add to draft"
    sourceDescription={sourceDescription}
    unavailableHint={unavailableHint}
    generate={generate}
    acceptDisabled={busy}
    reasonToReject={reasonToReject}
    onAccept={(text) => onDraftChange(draft + (draft && !draft.endsWith('\n') ? '\n' : '') + text)}
  />
}

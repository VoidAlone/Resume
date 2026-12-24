import { SuggestionPanel } from './SuggestionPanel'
import type { Suggestions } from './suggestionsApi'

interface Props {
  sourceDescription: string
  unavailableHint?: string
  generate: (signal: AbortSignal) => Promise<Suggestions>
  draft: string
  busy: boolean
  onDraftChange: (draft: string) => void
}

export function TitleSuggestionsPanel({ sourceDescription, unavailableHint, generate, draft, busy, onDraftChange }: Props) {
  return <SuggestionPanel
    heading="Title suggestions"
    generateLabel="Suggest titles"
    acceptLabel="Replace draft title"
    sourceDescription={sourceDescription}
    unavailableHint={unavailableHint}
    generate={generate}
    acceptDisabled={busy}
    reasonToReject={(text) => text.length > 200 || /[\r\n]/.test(text) ? 'Suggestion must be one line within 200 characters.' : text === draft.trim() ? 'Already the draft title.' : ''}
    onAccept={onDraftChange}
  />
}

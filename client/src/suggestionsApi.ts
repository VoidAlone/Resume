import { apiFetch } from './apiFetch'

interface Suggestion {
  text: string
  sourceExcerpt: string
}

export interface Suggestions {
  suggestions: Suggestion[]
  questions: string[]
}

function isSuggestion(value: unknown): value is Suggestion {
  return !!value && typeof value === 'object'
    && 'text' in value && typeof value.text === 'string' && Boolean(value.text.trim())
    && 'sourceExcerpt' in value && typeof value.sourceExcerpt === 'string' && Boolean(value.sourceExcerpt.trim())
}

export async function requestSuggestions(path: string, signal: AbortSignal, missingSource: string): Promise<Suggestions> {
  let response: Response
  try {
    response = await apiFetch(path, { method: 'POST', signal })
  } catch (error) {
    if (signal.aborted) throw error
    throw new Error('Could not reach the server. Check your connection and try again.')
  }
  if (response.status === 401) {
    throw new Error('Your session has expired. Copy any unsaved text, then sign out and sign in again.')
  }
  if (response.status === 404) throw new Error(missingSource)

  const data = await response.json().catch(() => null)
  if (response.status === 400) {
    const messages = Object.values(data?.errors ?? {}).flat().filter((message) => typeof message === 'string')
    throw new Error(messages.join(' ') || 'Check the saved source before requesting suggestions.')
  }
  if (!response.ok) {
    const detail = typeof data?.detail === 'string' ? data.detail.trim() : ''
    throw new Error(detail || 'The suggestion service is unavailable. Please try again.')
  }
  if (!Array.isArray(data?.suggestions) || !data.suggestions.every(isSuggestion)
    || !Array.isArray(data.questions) || !data.questions.every((question: unknown) => typeof question === 'string')) {
    throw new Error('The suggestion service returned an unexpected response. Please try again.')
  }
  return data
}

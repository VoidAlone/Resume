export interface NoteBullets {
  draft: string[]
  approved: string[]
}

export interface BulletSuggestion {
  text: string
  sourceExcerpt: string
}

export interface BulletSuggestions {
  suggestions: BulletSuggestion[]
  questions: string[]
}

export interface Contact {
  id: number
  fullName: string | null
  email: string | null
}

const serviceError = 'The resume service is unavailable. Please try again.'

async function request(token: string, path: string, options: RequestInit = {}, suggesting = false): Promise<Response> {
  let response: Response
  try {
    response = await fetch(`/api${path}`, {
      ...options,
      credentials: 'omit',
      headers: {
        Authorization: `Bearer ${token}`,
        ...(options.body ? { 'Content-Type': 'application/json' } : {}),
      },
    })
  } catch {
    throw new Error('Could not reach the server. Check your connection and try again.')
  }
  if (response.ok) return response
  if (response.status === 401) {
    throw new Error('Your session has expired. Copy any unsaved text, then sign out and sign in again.')
  }
  if (suggesting && response.status === 404) throw new Error('This work note is no longer available.')
  if (suggesting && [502, 503, 504].includes(response.status)) {
    const problem = await response.json().catch(() => null)
    const detail = typeof problem?.detail === 'string' ? problem.detail.trim() : ''
    throw new Error(detail || 'The suggestion service is unavailable. Please try again.')
  }
  if (response.status === 404) throw new Error('The requested note, approval, or contact is no longer available.')
  if (response.status === 400) {
    const data = await response.json().catch(() => null)
    const messages = Object.values(data?.errors ?? {}).flat().filter(
      (message): message is string => typeof message === 'string' && message.length > 0,
    )
    throw new Error(messages.join(' ') || 'Check your entries and try again.')
  }
  throw new Error(serviceError)
}

const isBulletList = (value: unknown): value is string[] =>
  Array.isArray(value) && value.every((text) => typeof text === 'string')

async function readBullets(response: Response): Promise<NoteBullets> {
  const data = await response.json().catch(() => null)
  if (!isBulletList(data?.draft) || !isBulletList(data?.approved)) throw new Error(serviceError)
  return data
}

export async function getBullets(token: string, noteId: number, signal: AbortSignal) {
  return readBullets(await request(token, `/work-notes/${noteId}/bullets`, { signal }))
}

function isSuggestion(value: unknown): value is BulletSuggestion {
  return !!value && typeof value === 'object'
    && 'text' in value && typeof value.text === 'string' && Boolean(value.text.trim())
    && 'sourceExcerpt' in value && typeof value.sourceExcerpt === 'string' && Boolean(value.sourceExcerpt.trim())
}

export async function suggestBullets(token: string, noteId: number, signal: AbortSignal): Promise<BulletSuggestions> {
  const response = await request(token, `/work-notes/${noteId}/bullets/suggest`, { method: 'POST', signal }, true)
  const data = await response.json().catch(() => null)
  if (!Array.isArray(data?.suggestions) || !data.suggestions.every(isSuggestion) || !isBulletList(data.questions)) {
    throw new Error('The suggestion service returned an unexpected response. Please try again.')
  }
  return data
}

export async function saveBullets(token: string, noteId: number, bullets: string[], approve: boolean) {
  return readBullets(await request(token, `/work-notes/${noteId}/bullets`, {
    method: 'PUT',
    body: JSON.stringify({ bullets, approve }),
  }))
}

export async function removeApproval(token: string, noteId: number) {
  return readBullets(await request(token, `/work-notes/${noteId}/bullets/approval`, { method: 'DELETE' }))
}

function isContact(value: unknown): value is Contact {
  return !!value && typeof value === 'object'
    && 'id' in value && typeof value.id === 'number' && Number.isSafeInteger(value.id) && value.id > 0
    && 'fullName' in value && (value.fullName === null || typeof value.fullName === 'string')
    && 'email' in value && (value.email === null || typeof value.email === 'string')
}

export async function listContacts(token: string, signal: AbortSignal): Promise<Contact[]> {
  const data = await (await request(token, '/contacts', { signal })).json().catch(() => null)
  if (!Array.isArray(data) || !data.every(isContact)) throw new Error(serviceError)
  return data.filter((contact) => contact.fullName?.trim())
}

export async function createContact(token: string, fullName: string, email: string): Promise<Contact> {
  const data = await (await request(token, '/contacts', {
    method: 'POST',
    body: JSON.stringify({ fullName, ...(email ? { email } : {}) }),
  })).json().catch(() => null)
  if (!isContact(data) || !data.fullName?.trim()) throw new Error(serviceError)
  return data
}

export async function fetchResumeHtml(token: string, noteId: number, contactId: number): Promise<Blob> {
  const response = await request(token, `/resumes/render?contactId=${contactId}&workNoteId=${noteId}`)
  if (response.headers.get('Content-Type')?.split(';')[0].trim().toLowerCase() !== 'text/html') {
    throw new Error('The server did not return a resume document. Please try again.')
  }
  return response.blob()
}

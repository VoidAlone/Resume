export interface WorkNote {
  id: number
  text: string
}

const serviceError = 'The work notes service is unavailable. Please try again.'

function isWorkNote(value: unknown): value is WorkNote {
  return !!value && typeof value === 'object'
    && 'id' in value && typeof value.id === 'number' && Number.isSafeInteger(value.id) && value.id > 0
    && 'text' in value && typeof value.text === 'string'
}

async function request(accessToken: string, path: string, options: RequestInit): Promise<Response> {
  let response: Response
  try {
    response = await fetch(`/api/work-notes${path}`, {
      ...options,
      credentials: 'omit',
      headers: {
        Authorization: `Bearer ${accessToken}`,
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
  if (response.status === 404 && path) {
    throw new Error('That note is no longer available.')
  }
  if (response.status === 400) {
    const data = await response.json().catch(() => null)
    const issues = data?.errors?.text
    if (Array.isArray(issues) && issues.length > 0) throw new Error(issues.join(' '))
    throw new Error('Check your note and try again.')
  }
  throw new Error(serviceError)
}

export async function listNotes(accessToken: string, signal: AbortSignal): Promise<WorkNote[]> {
  const response = await request(accessToken, '', { signal })
  const notes = await response.json().catch(() => null)
  if (!Array.isArray(notes) || !notes.every(isWorkNote)) throw new Error(serviceError)
  return notes
}

export async function saveNote(accessToken: string, text: string, id?: number): Promise<WorkNote> {
  const response = await request(accessToken, id === undefined ? '' : `/${id}`, {
    method: id === undefined ? 'POST' : 'PUT',
    body: JSON.stringify({ text }),
  })
  const note = await response.json().catch(() => null)
  if (!isWorkNote(note)) throw new Error(serviceError)
  return note
}

export async function deleteNote(accessToken: string, id: number): Promise<void> {
  await request(accessToken, `/${id}`, { method: 'DELETE' })
}

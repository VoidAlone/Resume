export interface NoteBullets {
  draft: string[]
  approved: string[]
}

export interface Contact {
  id: number
  fullName: string | null
  email: string | null
}

const serviceError = 'The resume service is unavailable. Please try again.'

async function request(token: string, path: string, options: RequestInit = {}): Promise<Response> {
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

async function readBullets(response: Response): Promise<NoteBullets> {
  const data = await response.json().catch(() => null)
  const isBulletList = (value: unknown) => Array.isArray(value) && value.every((text) => typeof text === 'string')
  if (!isBulletList(data?.draft) || !isBulletList(data?.approved)) throw new Error(serviceError)
  return data
}

export async function getBullets(token: string, noteId: number, signal: AbortSignal) {
  return readBullets(await request(token, `/work-notes/${noteId}/bullets`, { signal }))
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

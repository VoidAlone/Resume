import { apiFetch } from './apiFetch'

export interface ExperienceFields {
  title: string | null
  organization: string | null
  start: string | null
  end: string | null
  description: string | null
}

export interface Experience extends ExperienceFields {
  id: number
}

const serviceError = 'The experience service is unavailable. Please try again.'
const fields = ['title', 'organization', 'start', 'end', 'description'] as const

function isExperience(value: unknown): value is Experience {
  return !!value && typeof value === 'object'
    && 'id' in value && typeof value.id === 'number' && Number.isSafeInteger(value.id) && value.id > 0
    && fields.every((field) => {
      const member = (value as Partial<ExperienceFields>)[field]
      return member === null || typeof member === 'string'
    })
}

async function request(path: string, options: RequestInit): Promise<unknown> {
  let response: Response
  try {
    response = await apiFetch(`/experiences${path}`, options)
  } catch {
    throw new Error('Could not reach the server. Check your connection and try again.')
  }
  if (response.ok) return response.json().catch(() => null)
  if (response.status === 401) throw new Error('Your session has expired. Copy any unsaved text, then sign out and sign in again.')
  if (response.status === 404 && path) throw new Error('That experience is no longer available.')
  if (response.status === 400) {
    const data = await response.json().catch(() => null)
    const issues = Object.values(data?.errors ?? {}).flat().filter((issue) => typeof issue === 'string')
    throw new Error(issues.join(' ') || 'Check your experience and try again.')
  }
  throw new Error(serviceError)
}

export async function listExperiences(signal: AbortSignal): Promise<Experience[]> {
  const result = await request('', { signal })
  if (!Array.isArray(result) || !result.every(isExperience)) throw new Error(serviceError)
  return result
}

export async function saveExperience(experience: ExperienceFields, id?: number): Promise<Experience> {
  const body = Object.fromEntries(fields.map((field) => [field, experience[field]?.trim() || null]))
  const result = await request(id === undefined ? '' : `/${id}`, {
    method: id === undefined ? 'POST' : 'PUT',
    body: JSON.stringify(body),
  })
  if (!isExperience(result)) throw new Error(serviceError)
  return result
}

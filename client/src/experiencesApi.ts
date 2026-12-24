import { apiFetch } from './apiFetch'
import { requestSuggestions } from './suggestionsApi'

export interface ExperienceFields {
  title: string | null
  organization: string | null
  start: string | null
  end: string | null
  description: string | null
}

export interface Experience extends ExperienceFields {
  id: number
  hasApprovedRender: boolean
}

export interface ExperienceRenderFields {
  title: string
  organization: string
  start: string | null
  end: string | null
  bullets: string[]
}

export interface ExperienceRender {
  draft: ExperienceRenderFields | null
  approved: ExperienceRenderFields | null
}

const serviceError = 'The experience service is unavailable. Please try again.'
const fields = ['title', 'organization', 'start', 'end', 'description'] as const

function isExperience(value: unknown): value is Experience {
  return !!value && typeof value === 'object'
    && 'id' in value && typeof value.id === 'number' && Number.isSafeInteger(value.id) && value.id > 0
    && 'hasApprovedRender' in value && typeof value.hasApprovedRender === 'boolean'
    && fields.every((field) => {
      const member = (value as Partial<ExperienceFields>)[field]
      return member === null || typeof member === 'string'
    })
}

function isRenderFields(value: unknown): value is ExperienceRenderFields {
  return !!value && typeof value === 'object'
    && 'title' in value && typeof value.title === 'string'
    && 'organization' in value && typeof value.organization === 'string'
    && 'start' in value && (value.start === null || typeof value.start === 'string')
    && 'end' in value && (value.end === null || typeof value.end === 'string')
    && 'bullets' in value && Array.isArray(value.bullets) && value.bullets.every((bullet) => typeof bullet === 'string')
}

function parseRender(value: unknown): ExperienceRender {
  if (value && typeof value === 'object'
    && 'draft' in value && (value.draft === null || isRenderFields(value.draft))
    && 'approved' in value && (value.approved === null || isRenderFields(value.approved))) {
    return { draft: value.draft, approved: value.approved }
  }
  throw new Error(serviceError)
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

export async function loadExperienceRender(id: number, signal: AbortSignal): Promise<ExperienceRender> {
  return parseRender(await request(`/${id}/render`, { signal }))
}

export function suggestExperienceBullets(id: number, signal: AbortSignal) {
  return requestSuggestions(`/experiences/${id}/render/suggest-bullets`, signal, 'That experience is no longer available.')
}

export function suggestExperienceTitles(id: number, signal: AbortSignal) {
  return requestSuggestions(`/experiences/${id}/render/suggest-title`, signal, 'That experience is no longer available.')
}

export async function saveExperienceRender(id: number, fields: ExperienceRenderFields, approve: boolean): Promise<ExperienceRender> {
  return parseRender(await request(`/${id}/render`, {
    method: 'PUT',
    body: JSON.stringify({ ...fields, approve }),
  }))
}

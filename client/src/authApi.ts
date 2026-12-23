import { apiFetch } from './apiFetch'

interface Credentials {
  email: string
  password: string
}

export interface Session {
  email: string
}

const serviceError = 'The sign-in service is unavailable. Please try again.'
const passwordRequirements: Record<string, string> = {
  PasswordTooShort: 'Use a longer password.',
  PasswordRequiresLower: 'Include a lowercase letter.',
  PasswordRequiresUpper: 'Include an uppercase letter.',
  PasswordRequiresDigit: 'Include a number.',
  PasswordRequiresNonAlphanumeric: 'Include a symbol.',
  PasswordRequiresUniqueChars: 'Use more distinct characters.',
}

async function postAuth(path: string, credentials: Credentials): Promise<Response> {
  try {
    return await apiFetch(`/auth/${path}`, {
      method: 'POST',
      body: JSON.stringify(credentials),
    })
  } catch {
    throw new Error('Could not reach the server. Check your connection and try again.')
  }
}

export async function signIn(credentials: Credentials): Promise<Session> {
  const response = await postAuth('login?useCookies=true', credentials)
  if (response.status === 400 || response.status === 401 || response.status === 403) {
    throw new Error('Could not sign in with that email and password.')
  }
  if (!response.ok) throw new Error(serviceError)

  const session = await loadSession()
  if (!session) throw new Error('Could not start a session. Check that cookies are enabled and try again.')
  return session
}

export async function loadSession(signal?: AbortSignal): Promise<Session | null> {
  const response = await apiFetch('/auth/session', { signal })
  if (response.status === 401) return null
  if (!response.ok) throw new Error(serviceError)
  const data = await response.json().catch(() => null)
  if (typeof data?.email !== 'string' || !data.email) throw new Error(serviceError)
  return { email: data.email }
}

export async function endSession(): Promise<void> {
  const response = await apiFetch('/auth/logout', { method: 'POST' })
  if (!response.ok) throw new Error('Could not sign out. Please try again.')
}

export async function register(credentials: Credentials): Promise<void> {
  const response = await postAuth('register', credentials)
  if (response.ok) return
  if (response.status !== 400) throw new Error(serviceError)

  const data = await response.json().catch(() => null)
  const codes = Object.keys(data?.errors ?? {})
  // Give the same sign-in prompt for a new account and an existing email.
  if (codes.length && codes.every((code) => code === 'DuplicateUserName' || code === 'DuplicateEmail')) return

  const issues = codes
    .filter((code) => Object.hasOwn(passwordRequirements, code))
    .map((code) => passwordRequirements[code])
  if (codes.includes('InvalidEmail') || codes.includes('InvalidUserName')) {
    issues.unshift('Enter a valid email address.')
  }
  throw new Error(issues.join(' ') || 'Could not register. Check your details and try again.')
}

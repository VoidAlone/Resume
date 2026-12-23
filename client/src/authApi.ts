interface Credentials {
  email: string
  password: string
}

export interface Session {
  email: string
  accessToken: string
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
    return await fetch(`/api/auth/${path}`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      credentials: 'omit',
      body: JSON.stringify(credentials),
    })
  } catch {
    throw new Error('Could not reach the server. Check your connection and try again.')
  }
}

export async function signIn(credentials: Credentials): Promise<Session> {
  const response = await postAuth('login?useCookies=false', credentials)
  if (response.status === 400 || response.status === 401 || response.status === 403) {
    throw new Error('Could not sign in with that email and password.')
  }
  if (!response.ok) throw new Error(serviceError)

  const data = await response.json().catch(() => null)
  if (typeof data?.accessToken !== 'string' || !data.accessToken) {
    throw new Error(serviceError)
  }
  return { email: credentials.email, accessToken: data.accessToken }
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

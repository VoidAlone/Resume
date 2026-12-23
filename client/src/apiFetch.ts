export function apiFetch(path: string, options: RequestInit = {}) {
  const headers = new Headers(options.headers)
  if (!['GET', 'HEAD', 'OPTIONS'].includes(options.method?.toUpperCase() ?? 'GET')) {
    headers.set('X-Resume-Request', '1')
  }
  if (options.body) headers.set('Content-Type', 'application/json')
  return fetch(`/api${path}`, { ...options, headers, credentials: 'same-origin' })
}

import createClient from 'openapi-fetch'
import type { components, paths } from './schema'

export type User = components['schemas']['UserSummary']

let antiforgeryToken: Promise<string> | undefined

/** Call when the signed-in user changes: a token is only valid for the user it was issued to. */
export function forgetAntiforgeryToken() {
  antiforgeryToken = undefined
}

async function requestToken(): Promise<string> {
  const response = await fetch(new Request(new URL('/api/auth/antiforgery', window.location.origin)))
  if (!response.ok) throw new Error('Could not get an antiforgery token')
  return ((await response.json()) as components['schemas']['AntiforgeryToken']).token
}

async function sendWithToken(request: Request): Promise<Response> {
  antiforgeryToken ??= requestToken()
  try {
    const attempt = request.clone()
    attempt.headers.set('X-XSRF-TOKEN', await antiforgeryToken)
    return await fetch(attempt)
  } catch (error) {
    forgetAntiforgeryToken() // Do not keep a failed token request for the next attempt.
    throw error
  }
}

async function isStaleToken(response: Response): Promise<boolean> {
  if (response.status !== 400) return false
  const problem = (await response.clone().json().catch(() => null)) as { type?: string } | null
  return problem?.type === 'urn:taskflow:antiforgery'
}

/** Adds the antiforgery token to changes. Replaces a stale one, such as after signing in from another tab. */
async function fetchWithAntiforgery(request: Request): Promise<Response> {
  if (request.method === 'GET') return fetch(request)
  const response = await sendWithToken(request)
  if (!(await isStaleToken(response))) return response
  forgetAntiforgeryToken()
  return sendWithToken(request)
}

export const api = createClient<paths>({ baseUrl: window.location.origin, fetch: fetchWithAntiforgery })

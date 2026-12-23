import { render } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { vi } from 'vitest'
import { App } from './App'
import { Providers } from './Providers'

export const json = (body: unknown, status = 200) => Response.json(body, { status })
export const noContent = () => new Response(null, { status: 204 })

type Answers = Record<string, (body: unknown) => Response | Promise<Response>>

export const ada = { id: 'ada', displayName: 'Ada Lovelace', email: 'ada@example.com' }
export const signedOut: Answers = { 'GET /api/auth/me': () => json({}, 401) }
export const signedIn: Answers = { 'GET /api/auth/me': () => json(ada), 'GET /api/workspaces': () => json([]) }

/** Runs the whole app at `path` with canned API answers, keyed by method and path. */
export function openApp(path: string, answers: Answers) {
  vi.stubGlobal('fetch', async (input: Request | string) => {
    const request = new Request(input)
    const key = `${request.method} ${new URL(request.url).pathname}`
    if (key === 'GET /api/auth/antiforgery') return json({ token: 't' })
    const text = await request.text()
    return answers[key]?.(text ? JSON.parse(text) : undefined) ?? json({ title: `No answer for ${key}` }, 500)
  })
  render(
    <Providers>
      <MemoryRouter initialEntries={[path]}>
        <App />
      </MemoryRouter>
    </Providers>,
  )
  return userEvent.setup()
}

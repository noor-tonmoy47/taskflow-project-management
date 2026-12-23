import { beforeEach, expect, test, vi } from 'vitest'
import { api, forgetAntiforgeryToken } from './client'

const json = (body: unknown, status = 200) => Response.json(body, { status })
const credentials = { email: 'ada@example.com', password: 'correct horse battery' }

/** Answers token requests with token-1, token-2, ... and everything else with `answer`. */
function stubServer(answer: (request: Request) => Response) {
  let issued = 0
  const sent: Request[] = []
  vi.stubGlobal('fetch', async (input: Request | string) => {
    const request = new Request(input)
    if (request.url.endsWith('/api/auth/antiforgery')) return json({ token: `token-${++issued}` })
    sent.push(request)
    return answer(request)
  })
  return sent
}

beforeEach(forgetAntiforgeryToken)

test('a change carries an antiforgery token', async () => {
  const sent = stubServer(() => json({}))

  await api.POST('/api/auth/sign-in', { body: credentials })

  expect(sent.map((r) => r.headers.get('X-XSRF-TOKEN'))).toEqual(['token-1'])
})

test('a stale token is replaced and the change sent again with its body', async () => {
  const sent = stubServer((r) =>
    r.headers.get('X-XSRF-TOKEN') === 'token-1'
      ? json({ type: 'urn:taskflow:antiforgery' }, 400)
      : json({ id: '1', email: credentials.email }),
  )

  const { data } = await api.POST('/api/auth/sign-in', { body: credentials })

  expect(data?.email).toBe(credentials.email)
  expect(await sent[1]?.json()).toEqual(credentials)
})

test('invalid input is not sent twice', async () => {
  const sent = stubServer(() => json({ errors: { email: ['Enter a valid email address.'] } }, 400))

  await api.POST('/api/auth/register', { body: { displayName: 'Ada', ...credentials } })

  expect(sent).toHaveLength(1)
})

test('a rejected token is retried only once', async () => {
  const sent = stubServer(() => json({ type: 'urn:taskflow:antiforgery' }, 400))

  await api.POST('/api/auth/sign-out')

  expect(sent).toHaveLength(2)
})

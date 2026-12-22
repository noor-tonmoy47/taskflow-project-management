import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, test, vi } from 'vitest'
import { App } from './App'
import { Providers } from './Providers'

const json = (body: unknown, status = 200) => Response.json(body, { status })

/** Runs the whole app at `path` with canned API answers, keyed by the last part of the URL. */
function openApp(path: string, answers: Record<string, () => Response>) {
  vi.stubGlobal('fetch', async (input: Request | string) => {
    const name = new Request(input).url.split('/').at(-1) ?? ''
    if (name === 'antiforgery') return json({ token: 't' })
    return answers[name]?.() ?? new Response(null, { status: 404 })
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

const signedOut = { me: () => json({}, 401) }
const signedIn = { me: () => json({ id: '1', email: 'ada@example.com' }) }

test('a signed-out visitor is sent to sign in', async () => {
  openApp('/', signedOut)

  expect(await screen.findByRole('heading', { name: 'Sign in' })).toBeInTheDocument()
})

test('a signed-in user skips the sign-in page', async () => {
  openApp('/sign-in', signedIn)

  expect(await screen.findByText('ada@example.com')).toBeInTheDocument()
})

test('a refused sign-in explains why and keeps the email', async () => {
  const user = openApp('/sign-in', {
    ...signedOut,
    'sign-in': () => json({ detail: 'The email or password is incorrect.' }, 401),
  })

  await user.type(await screen.findByLabelText('Email'), 'ada@example.com')
  await user.type(screen.getByLabelText('Password'), 'wrong password')
  await user.click(screen.getByRole('button', { name: 'Sign in' }))

  expect(await screen.findByRole('alert')).toHaveTextContent('The email or password is incorrect.')
  expect(screen.getByLabelText('Email')).toHaveValue('ada@example.com')
})

test('a field error is tied to its field, which gets focus', async () => {
  const user = openApp('/register', {
    ...signedOut,
    register: () => json({ errors: { password: ['Use at least 12 characters.'] } }, 400),
  })

  await user.type(await screen.findByLabelText('Email'), 'ada@example.com')
  await user.type(screen.getByLabelText('Password'), 'short')
  await user.click(screen.getByRole('button', { name: 'Create account' }))

  const password = screen.getByLabelText('Password')
  await vi.waitFor(() => expect(password).toBeInvalid())
  expect(password).toHaveAccessibleDescription('Use at least 12 characters.')
  expect(password).toHaveFocus()
})

test('too many attempts asks the user to wait', async () => {
  const user = openApp('/sign-in', { ...signedOut, 'sign-in': () => json({ status: 429 }, 429) })

  await user.click(await screen.findByRole('button', { name: 'Sign in' }))

  expect(await screen.findByRole('alert')).toHaveTextContent('Too many attempts. Wait a minute, then try again.')
})

test('an unreachable server is reported, with a way to retry', async () => {
  let down = true
  const user = openApp('/', { me: () => (down ? json({}, 500) : json({ id: '1', email: 'ada@example.com' })) })

  const retry = await screen.findByRole('button', { name: 'Try again' })
  down = false
  await user.click(retry)

  expect(await screen.findByText('ada@example.com')).toBeInTheDocument()
})

test('signing out returns to the sign-in page', async () => {
  const user = openApp('/', { ...signedIn, 'sign-out': () => new Response(null, { status: 204 }) })

  await user.click(await screen.findByRole('button', { name: 'Sign out' }))

  expect(await screen.findByRole('heading', { name: 'Sign in' })).toBeInTheDocument()
})

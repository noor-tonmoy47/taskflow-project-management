import { screen } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { ada, json, noContent, openApp, signedIn, signedOut } from './test-app'

test('a signed-out visitor is sent to sign in', async () => {
  openApp('/', signedOut)

  expect(await screen.findByRole('heading', { name: 'Sign in' })).toBeInTheDocument()
})

test('a signed-in user skips the sign-in page', async () => {
  openApp('/sign-in', signedIn)

  expect(await screen.findByText('Ada Lovelace')).toBeInTheDocument()
})

test('a refused sign-in explains why and keeps the email', async () => {
  const user = openApp('/sign-in', {
    ...signedOut,
    'POST /api/auth/sign-in': () => json({ detail: 'The email or password is incorrect.' }, 401),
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
    'POST /api/auth/register': () => json({ errors: { password: ['Use at least 12 characters.'] } }, 400),
  })

  await user.type(await screen.findByLabelText('Password'), 'short')
  await user.click(screen.getByRole('button', { name: 'Create account' }))

  const password = screen.getByLabelText('Password')
  await vi.waitFor(() => expect(password).toBeInvalid())
  expect(password).toHaveAccessibleDescription('Use at least 12 characters.')
  expect(password).toHaveFocus()
})

test('registration sends the name people will see', async () => {
  const register = vi.fn(() => json(ada))
  const user = openApp('/register', { ...signedOut, 'POST /api/auth/register': register, 'GET /api/workspaces': () => json([]) })

  await user.type(await screen.findByLabelText('Name'), 'Ada Lovelace')
  await user.type(screen.getByLabelText('Email'), 'ada@example.com')
  await user.type(screen.getByLabelText('Password'), 'correct horse battery')
  await user.click(screen.getByRole('button', { name: 'Create account' }))

  expect(await screen.findByText('Ada Lovelace')).toBeInTheDocument()
  expect(register).toHaveBeenCalledWith({ displayName: 'Ada Lovelace', email: 'ada@example.com', password: 'correct horse battery' })
})

test('too many attempts asks the user to wait', async () => {
  const user = openApp('/sign-in', { ...signedOut, 'POST /api/auth/sign-in': () => json({ status: 429 }, 429) })

  await user.click(await screen.findByRole('button', { name: 'Sign in' }))

  expect(await screen.findByRole('alert')).toHaveTextContent('Too many attempts. Wait a minute, then try again.')
})

test('an unreachable server is reported, with a way to retry', async () => {
  let down = true
  const user = openApp('/', { ...signedIn, 'GET /api/auth/me': () => (down ? json({}, 500) : json(ada)) })

  const retry = await screen.findByRole('button', { name: 'Try again' })
  down = false
  await user.click(retry)

  expect(await screen.findByText('Ada Lovelace')).toBeInTheDocument()
})

test('signing out returns to the sign-in page', async () => {
  const user = openApp('/', { ...signedIn, 'POST /api/auth/sign-out': noContent })

  await user.click(await screen.findByRole('button', { name: 'Sign out' }))

  expect(await screen.findByRole('heading', { name: 'Sign in' })).toBeInTheDocument()
})

test('a session that ends while working leads to sign in', async () => {
  openApp('/', { ...signedIn, 'GET /api/workspaces': () => json({}, 401) })

  expect(await screen.findByRole('heading', { name: 'Sign in' })).toBeInTheDocument()
})

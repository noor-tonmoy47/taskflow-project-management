import { screen, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { ada, json, noContent, openApp, signedIn, signedOut } from '../test-app'

const apollo = (role: string) => ({ id: 'w1', name: 'Apollo', role })
const grace = { userId: 'grace', displayName: 'Grace Hopper', email: 'grace@example.com', role: 'Owner' }
const linus = { userId: 'linus', displayName: 'Linus Pauling', email: 'linus@example.com', role: 'Member' }
const me = (role: string) => ({ userId: ada.id, displayName: ada.displayName, email: ada.email, role })

const inWorkspace = (role: string) => ({
  ...signedIn,
  'GET /api/workspaces': () => json([apollo(role)]),
  'GET /api/workspaces/w1': () => json(apollo(role)),
  'GET /api/workspaces/w1/members': () => json(role === 'Owner' ? [me(role), linus] : [grace, me(role), linus]),
  'GET /api/workspaces/w1/invitations': () => json([]),
})

const row = async (name: string) => within((await screen.findByText(name)).closest('li') as HTMLElement)

test('someone without a workspace creates one and lands in it', async () => {
  const user = openApp('/', {
    ...signedIn,
    'POST /api/workspaces': () => json(apollo('Owner'), 201),
    'GET /api/workspaces/w1': () => json(apollo('Owner')),
  })

  expect(await screen.findByRole('heading', { name: 'Create your first workspace' })).toBeInTheDocument()
  await user.type(screen.getByLabelText('Workspace name'), 'Apollo')
  await user.click(screen.getByRole('button', { name: 'Create workspace' }))

  expect(await screen.findByRole('heading', { name: 'Apollo' })).toBeInTheDocument()
})

test('a rejected name is explained at the field', async () => {
  const user = openApp('/', {
    ...signedIn,
    'POST /api/workspaces': () => json({ errors: { name: ['Enter a name between 1 and 80 characters.'] } }, 400),
  })

  await user.click(await screen.findByRole('button', { name: 'Create workspace' }))

  await vi.waitFor(() =>
    expect(screen.getByLabelText('Workspace name')).toHaveAccessibleDescription('Enter a name between 1 and 80 characters.'),
  )
})

test('a workspace that is gone or closed to you says so', async () => {
  openApp('/workspaces/w1', { ...signedIn, 'GET /api/workspaces/w1': () => json({}, 404) })

  expect(await screen.findByRole('heading', { name: 'This workspace isn’t available' })).toBeInTheDocument()
})

test('a viewer sees the members but no way to manage them', async () => {
  openApp('/workspaces/w1/members', inWorkspace('Viewer'))

  expect(await screen.findByText('grace@example.com')).toBeInTheDocument()
  expect(screen.queryByRole('combobox')).not.toBeInTheDocument()
  expect(screen.queryByRole('button', { name: /remove|create link/i })).not.toBeInTheDocument()
  expect(screen.queryByRole('link', { name: 'Settings' })).not.toBeInTheDocument()
  expect(screen.getByRole('button', { name: 'Leave workspace' })).toBeInTheDocument()
})

test('an admin manages only the roles below their own', async () => {
  openApp('/workspaces/w1/members', inWorkspace('Admin'))

  const role = (await row('Linus Pauling')).getByRole('combobox', { name: 'Role for Linus Pauling' })
  expect(within(role).getAllByRole('option').map((o) => o.textContent)).toEqual(['Member', 'Viewer'])
  expect((await row('Grace Hopper')).queryByRole('combobox')).not.toBeInTheDocument()
  expect(within(screen.getByRole('combobox', { name: 'Role for the new person' })).queryByRole('option', { name: 'Admin' })).toBeNull()
})

test('the owner cannot leave', async () => {
  openApp('/workspaces/w1/members', inWorkspace('Owner'))

  await row('Linus Pauling')
  expect(screen.queryByRole('button', { name: 'Leave workspace' })).not.toBeInTheDocument()
})

test('removing someone asks first', async () => {
  const remove = vi.fn(noContent)
  const user = openApp('/workspaces/w1/members', { ...inWorkspace('Owner'), 'DELETE /api/workspaces/w1/members/linus': remove })

  await user.click((await row('Linus Pauling')).getByRole('button', { name: 'Remove Linus Pauling' }))
  expect(remove).not.toHaveBeenCalled()
  await user.click((await row('Linus Pauling')).getByRole('button', { name: 'Yes, remove' }))

  await vi.waitFor(() => expect(remove).toHaveBeenCalledOnce())
})

test('a role changed by someone else in the meantime is reported', async () => {
  const user = openApp('/workspaces/w1/members', {
    ...inWorkspace('Owner'),
    'PUT /api/workspaces/w1/members/linus/role': () => json({ detail: 'Someone else changed this person’s role.' }, 409),
  })

  await user.selectOptions((await row('Linus Pauling')).getByRole('combobox'), 'Viewer')

  expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this person’s role.')
})

test('a new link is shown once and can be copied', async () => {
  const user = openApp('/workspaces/w1/members', {
    ...inWorkspace('Owner'),
    'POST /api/workspaces/w1/invitations': () =>
      json({ id: 'i1', token: 'secret-token', role: 'Member', expiresAt: '2026-12-30T10:00:00Z' }, 201),
  })

  await user.click(await screen.findByRole('button', { name: 'Create link' }))
  const link = `${window.location.origin}/invite#secret-token`
  expect(await screen.findByLabelText('Invitation link')).toHaveValue(link)
  await user.click(screen.getByRole('button', { name: 'Copy link' }))

  expect(await navigator.clipboard.readText()).toBe(link)
  expect(await screen.findByRole('button', { name: 'Copied' })).toBeInTheDocument()
})

test('a link created while the list is still loading appears in it', async () => {
  const link = { id: 'i1', role: 'Member', createdBy: 'Ada Lovelace', expiresAt: '2026-12-30T10:00:00Z' }
  let finishFirstLoad = () => {}
  let created = false
  const user = openApp('/workspaces/w1/members', {
    ...inWorkspace('Owner'),
    'GET /api/workspaces/w1/invitations': () =>
      created ? json([link]) : new Promise((resolve) => { finishFirstLoad = () => resolve(json([])) }),
    'POST /api/workspaces/w1/invitations': () => {
      created = true
      return json({ ...link, token: 'secret-token' }, 201)
    },
  })

  await user.click(await screen.findByRole('button', { name: 'Create link' }))
  await screen.findByLabelText('Invitation link')
  finishFirstLoad()

  expect(await screen.findByRole('heading', { name: 'Unused links' })).toBeInTheDocument()
})

test('deleting needs the workspace name typed exactly', async () => {
  const remove = vi.fn(noContent)
  const user = openApp('/workspaces/w1/settings', { ...inWorkspace('Owner'), 'DELETE /api/workspaces/w1': remove })

  const button = await screen.findByRole('button', { name: 'Delete workspace' })
  expect(button).toBeDisabled()
  await user.type(screen.getByLabelText('Type Apollo to confirm'), 'Apollo')
  await user.click(button)

  await vi.waitFor(() => expect(remove).toHaveBeenCalledOnce())
})

test('an admin can rename but not delete', async () => {
  openApp('/workspaces/w1/settings', inWorkspace('Admin'))

  expect(await screen.findByRole('button', { name: 'Save name' })).toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Delete workspace' })).not.toBeInTheDocument()
})

const invitation = { workspaceName: 'Apollo', role: 'Member', invitedBy: 'Grace Hopper', joinedWorkspaceId: null }

test('a signed-out person sees the invitation, signs in and returns to it', async () => {
  const user = openApp('/invite#secret-token', {
    ...signedOut,
    'POST /api/invitations/preview': (body) => {
      expect(body).toEqual({ token: 'secret-token' })
      return json(invitation)
    },
    'POST /api/auth/sign-in': () => json(ada),
    'POST /api/invitations/accept': () => json(apollo('Member')),
    'GET /api/workspaces/w1': () => json(apollo('Member')),
  })

  expect(await screen.findByRole('heading', { name: 'Join Apollo' })).toBeInTheDocument()
  expect(screen.getByText(/Grace Hopper invited you/)).toBeInTheDocument()
  await user.click(screen.getByRole('link', { name: 'Create an account' }))
  await user.click(await screen.findByRole('link', { name: 'Sign in' }))
  await user.click(await screen.findByRole('button', { name: 'Sign in' }))
  await user.click(await screen.findByRole('button', { name: 'Join workspace' }))

  expect(await screen.findByRole('heading', { name: 'Apollo' })).toBeInTheDocument()
})

test('a member who opens a link goes to the workspace', async () => {
  openApp('/invite#secret-token', {
    ...inWorkspace('Admin'),
    'POST /api/invitations/preview': () => json({ ...invitation, joinedWorkspaceId: 'w1' }),
  })

  expect(await screen.findByRole('heading', { name: 'Apollo' })).toBeInTheDocument()
})

test('a link that no longer works says what to do', async () => {
  openApp('/invite#old', {
    ...signedIn,
    'POST /api/invitations/preview': () => json({ detail: 'This invitation is no longer valid. Ask for a new link.' }, 404),
  })

  expect(await screen.findByText('This invitation is no longer valid. Ask for a new link.')).toBeInTheDocument()
})

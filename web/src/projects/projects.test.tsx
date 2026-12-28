import { screen, waitFor, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { ada, json, noContent, openApp, signedIn } from '../test-app'

const members = [
  { userId: ada.id, displayName: ada.displayName, email: ada.email, role: 'Owner' },
  { userId: 'grace', displayName: 'Grace Hopper', email: 'grace@example.com', role: 'Member' },
]
const card = {
  id: 't1', title: 'Book the venue', assigneeId: 'grace', priority: 'High', dueDate: '2027-01-15', labels: ['events'], version: 3,
}
const details = { ...card, columnId: 'c1', description: 'Room for 40' }
const board = (changes = {}) => ({
  id: 'p1',
  name: 'Launch',
  isArchived: false,
  columns: [
    { id: 'c1', name: 'To do', tasks: [card] },
    { id: 'c2', name: 'In progress', tasks: [] },
    { id: 'c3', name: 'Done', tasks: [] },
  ],
  ...changes,
})

const api = '/api/workspaces/w1'
const boardPage = '/workspaces/w1/projects/p1'
const taskPage = `${boardPage}/tasks/t1`
const inProject = (role: string, shown = board()) => ({
  ...signedIn,
  [`GET ${api}`]: () => json({ id: 'w1', name: 'Apollo', role }),
  [`GET ${api}/members`]: () => json(members),
  [`GET ${api}/projects`]: () => json([{ id: 'p1', name: 'Launch', isArchived: shown.isArchived }]),
  [`GET ${api}/projects/p1`]: () => json(shown),
  [`GET ${api}/projects/p1/tasks/t1`]: () => json(details),
})

const column = async (name: string) => within(await screen.findByRole('region', { name }))

test('an owner creates the first project and lands on its board', async () => {
  const user = openApp('/workspaces/w1', {
    ...inProject('Owner'),
    [`GET ${api}/projects`]: () => json([]),
    [`POST ${api}/projects`]: (body) => {
      expect(body).toEqual({ name: 'Launch' })
      return json({ id: 'p1', name: 'Launch', isArchived: false }, 201)
    },
  })

  expect(await screen.findByRole('heading', { name: 'Create your first project' })).toBeInTheDocument()
  await user.type(screen.getByLabelText('Project name'), 'Launch')
  await user.click(screen.getByRole('button', { name: 'Create project' }))

  expect(await screen.findByRole('heading', { name: 'Launch' })).toBeInTheDocument()
  expect((await column('To do')).getByRole('link', { name: 'Book the venue' })).toBeInTheDocument()
  expect(screen.getByRole('link', { name: 'Projects' })).toHaveAttribute('aria-current', 'page')
  await user.click(screen.getByRole('link', { name: 'Members' }))
  expect(screen.getByRole('link', { name: 'Projects' })).not.toHaveAttribute('aria-current')
})

test('a member of a workspace without projects is told who can create one', async () => {
  openApp('/workspaces/w1', { ...inProject('Member'), [`GET ${api}/projects`]: () => json([]) })

  expect(await screen.findByText(/An Owner or Admin can create the first one/)).toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Create project' })).not.toBeInTheDocument()
})

test('archived projects are listed apart from the others', async () => {
  openApp('/workspaces/w1', {
    ...inProject('Viewer'),
    [`GET ${api}/projects`]: () => json([{ id: 'p1', name: 'Launch', isArchived: false }, { id: 'p2', name: 'Old site', isArchived: true }]),
  })

  const archived = within(await screen.findByRole('region', { name: 'Archived' }))
  expect(archived.getByRole('link', { name: 'Old site' })).toBeInTheDocument()
  expect(archived.queryByRole('link', { name: 'Launch' })).not.toBeInTheDocument()
})

test('a card shows who has the task, when it is due, its priority and its labels', async () => {
  openApp(boardPage, inProject('Viewer'))

  const shown = within((await (await column('To do')).findByText('Book the venue')).closest('li') as HTMLElement)
  expect(await shown.findByText('Grace Hopper')).toBeInTheDocument()
  expect(shown.getByText('Due 15 Jan 2027')).toBeInTheDocument()
  expect(shown.getByText('High priority')).toBeInTheDocument()
  expect(shown.getByText('events')).toBeInTheDocument()
})

test('someone who left the workspace is shown as a former member', async () => {
  openApp(boardPage, { ...inProject('Viewer'), [`GET ${api}/members`]: () => json([members[0]]) })

  expect(await screen.findByText('Former member')).toBeInTheDocument()
})

test('a viewer sees the board and a task without any way to change them', async () => {
  const user = openApp(boardPage, inProject('Viewer'))

  const link = await screen.findByRole('link', { name: 'Book the venue' })
  expect(screen.queryByRole('button', { name: /add/i })).not.toBeInTheDocument()
  expect(screen.queryByRole('link', { name: 'Project settings' })).not.toBeInTheDocument()
  await user.click(link)

  expect(await screen.findByText('Room for 40')).toBeInTheDocument()
  expect(screen.queryByRole('textbox')).not.toBeInTheDocument()
  expect(screen.queryByRole('button', { name: /save|delete/i })).not.toBeInTheDocument()
})

test('a member adds a task to a column but does not manage the project', async () => {
  let added = false
  const user = openApp(boardPage, {
    ...inProject('Member'),
    [`GET ${api}/projects/p1`]: () => {
      const shown = board()
      if (added) shown.columns[1]?.tasks.push({ ...card, id: 't2', title: 'Send invites' })
      return json(shown)
    },
    [`POST ${api}/projects/p1/tasks`]: (body) => {
      expect(body).toEqual({ columnId: 'c2', title: 'Send invites' })
      added = true
      return json(details, 201)
    },
  })

  const title = await screen.findByLabelText('New task in In progress')
  await user.type(title, 'Send invites{Enter}')

  expect(await (await column('In progress')).findByRole('link', { name: 'Send invites' })).toBeInTheDocument()
  await waitFor(() => expect(title).toHaveValue(''))
  expect(screen.queryByRole('link', { name: 'Project settings' })).not.toBeInTheDocument()
})

test('saving a task sends every field and returns to the board', async () => {
  const save = vi.fn<(body: unknown) => Response>(() => json({ ...details, version: 4 }))
  const user = openApp(taskPage, { ...inProject('Member'), [`PUT ${api}/projects/p1/tasks/t1`]: save })

  const title = await screen.findByLabelText('Title')
  await screen.findByRole('option', { name: 'Grace Hopper' })
  await user.clear(title)
  await user.type(title, 'Book a bigger venue')
  await user.selectOptions(screen.getByLabelText('Assignee'), 'Ada Lovelace')
  await user.selectOptions(screen.getByLabelText('Priority'), 'Low')
  await user.clear(screen.getByLabelText('Due date'))
  await user.type(screen.getByLabelText('Labels'), ', travel')
  await user.click(screen.getByRole('button', { name: 'Save task' }))

  expect(await column('To do')).toBeDefined()
  expect(save).toHaveBeenCalledExactlyOnceWith({
    title: 'Book a bigger venue',
    description: 'Room for 40',
    assigneeId: 'ada',
    priority: 'Low',
    dueDate: null,
    labels: ['events', 'travel'],
    version: 3,
  })
})

test('a task of someone who left keeps its assignee when saved', async () => {
  const save = vi.fn<(body: unknown) => Response>(() => json({ ...details, version: 4 }))
  const user = openApp(taskPage, {
    ...inProject('Member'),
    [`GET ${api}/members`]: () => json([members[0]]),
    [`PUT ${api}/projects/p1/tasks/t1`]: save,
  })

  expect(await screen.findByLabelText('Assignee')).toHaveDisplayValue('Former member')
  await user.click(screen.getByRole('button', { name: 'Save task' }))

  await waitFor(() => expect(save).toHaveBeenCalledWith(expect.objectContaining({ assigneeId: 'grace' })))
})

test('labels already on the board can be added with one press', async () => {
  const shown = board()
  shown.columns[2]?.tasks.push({ ...card, id: 't2', labels: ['travel', 'events'] })
  const user = openApp(taskPage, inProject('Member', shown))

  await user.click(await screen.findByRole('button', { name: 'Add label travel' }))

  expect(screen.getByLabelText('Labels')).toHaveValue('events, travel')
  expect(screen.queryByRole('button', { name: /Add label/ })).not.toBeInTheDocument()
})

test('a refused field is explained where it was entered', async () => {
  const user = openApp(taskPage, {
    ...inProject('Member'),
    [`PUT ${api}/projects/p1/tasks/t1`]: () => json({ errors: { labels: ['Use at most 10 labels.'] } }, 400),
  })

  await user.click(await screen.findByRole('button', { name: 'Save task' }))

  await waitFor(() => expect(screen.getByLabelText('Labels')).toHaveAccessibleDescription('Use at most 10 labels.'))
  expect(screen.getByLabelText('Labels')).toHaveFocus()
})

/** Opens the task, then lets someone else change it before Ada saves her own title. */
async function saveOverNewerVersion() {
  let current = details
  const save = vi.fn((body: unknown) => {
    if ((body as { version: number }).version === current.version) return json(current)
    return json({ detail: 'Someone else changed this task.' }, 409)
  })
  const user = openApp(taskPage, {
    ...inProject('Member'),
    [`GET ${api}/projects/p1/tasks/t1`]: () => json(current),
    [`PUT ${api}/projects/p1/tasks/t1`]: save,
  })
  const title = await screen.findByLabelText('Title')
  await screen.findByRole('option', { name: 'Grace Hopper' })
  current = { ...details, title: 'Book the big hall', assigneeId: 'ada', version: 4 }
  await user.clear(title)
  await user.type(title, 'My title')
  await user.click(screen.getByRole('button', { name: 'Save task' }))
  await screen.findByRole('button', { name: 'Save my version' })
  return { user, save, notice: within(screen.getByRole('alert')) }
}

test('saving over a newer version keeps what was typed and shows what changed', async () => {
  const { user, save, notice } = await saveOverNewerVersion()

  expect(screen.getByLabelText('Title')).toHaveValue('My title')
  expect(notice.getByText('Book the big hall')).toBeInTheDocument()
  expect(notice.getByText('Ada Lovelace')).toBeInTheDocument()
  expect(notice.queryByText('Priority')).not.toBeInTheDocument()
  await user.click(screen.getByRole('button', { name: 'Save my version' }))

  expect(await column('To do')).toBeDefined()
  expect(save).toHaveBeenLastCalledWith(expect.objectContaining({ title: 'My title', assigneeId: 'grace', version: 4 }))
})

test('after a conflict the current version can be used instead', async () => {
  const { user } = await saveOverNewerVersion()

  await user.click(screen.getByRole('button', { name: 'Use the current version' }))

  expect(screen.getByLabelText('Title')).toHaveValue('Book the big hall')
  expect(screen.getByLabelText('Title')).toHaveFocus()
  expect(screen.getByLabelText('Assignee')).toHaveDisplayValue('Ada Lovelace')
  expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  expect(screen.getByRole('button', { name: 'Save task' })).toBeInTheDocument()
})

test('deleting a task asks first and returns to the board', async () => {
  const remove = vi.fn(noContent)
  const user = openApp(taskPage, { ...inProject('Member'), [`DELETE ${api}/projects/p1/tasks/t1`]: remove })

  await user.click(await screen.findByRole('button', { name: 'Delete task' }))
  expect(remove).not.toHaveBeenCalled()
  await user.click(screen.getByRole('button', { name: 'Yes, delete' }))

  expect(await column('To do')).toBeDefined()
  expect(remove).toHaveBeenCalledOnce()
})

test('a task or project that is gone says so', async () => {
  const user = openApp(taskPage, { ...inProject('Member'), [`GET ${api}/projects/p1/tasks/t1`]: () => json({}, 404) })

  expect(await screen.findByRole('heading', { name: 'This task isn’t available' })).toBeInTheDocument()
  await user.click(screen.getByRole('link', { name: 'Board' }))
  expect(await column('To do')).toBeDefined()
})

test('a project that does not exist says so', async () => {
  openApp(boardPage, { ...inProject('Member'), [`GET ${api}/projects/p1`]: () => json({}, 404) })

  expect(await screen.findByRole('heading', { name: 'This project isn’t available' })).toBeInTheDocument()
})

test('an archived project is read-only and an admin can restore it', async () => {
  let archived = true
  const user = openApp(boardPage, {
    ...inProject('Admin'),
    [`GET ${api}/projects/p1`]: () => json(board({ isArchived: archived })),
    [`POST ${api}/projects/p1/restore`]: () => {
      archived = false
      return noContent()
    },
  })

  expect(await screen.findByText(/This project is archived/)).toBeInTheDocument()
  expect(screen.queryByLabelText('New task in To do')).not.toBeInTheDocument()
  expect(screen.queryByRole('link', { name: 'Project settings' })).not.toBeInTheDocument()
  await user.click(screen.getByRole('button', { name: 'Restore project' }))

  expect(await screen.findByLabelText('New task in To do')).toBeInTheDocument()
})

test('members cannot restore an archived project', async () => {
  openApp(boardPage, inProject('Member', board({ isArchived: true })))

  expect(await screen.findByText(/This project is archived/)).toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Restore project' })).not.toBeInTheDocument()
})

test('an admin renames, reorders and adds columns', async () => {
  const calls: unknown[] = []
  const record = (name: string) => (body: unknown) => {
    calls.push([name, body])
    return noContent()
  }
  const user = openApp(`${boardPage}/settings`, {
    ...inProject('Admin'),
    [`PATCH ${api}/projects/p1/columns/c1`]: record('rename'),
    [`PUT ${api}/projects/p1/columns/c1/position`]: record('move first'),
    [`PUT ${api}/projects/p1/columns/c3/position`]: record('move last'),
    [`POST ${api}/projects/p1/columns`]: record('add'),
  })

  const name = await screen.findByLabelText('Name of To do')
  expect(screen.getByRole('button', { name: 'Move up To do' })).toBeDisabled()
  expect(screen.getByRole('button', { name: 'Move down Done' })).toBeDisabled()
  await user.clear(name)
  await user.type(name, 'Backlog{Enter}')
  await waitFor(() => expect(calls).toHaveLength(1))
  await user.click(screen.getByRole('button', { name: 'Move down To do' }))
  await waitFor(() => expect(calls).toHaveLength(2))
  await user.click(screen.getByRole('button', { name: 'Move up Done' }))
  await waitFor(() => expect(calls).toHaveLength(3))
  await user.type(screen.getByLabelText('New column'), 'Released{Enter}')

  await waitFor(() =>
    expect(calls).toEqual([
      ['rename', { name: 'Backlog' }],
      ['move first', { afterColumnId: 'c2' }],
      ['move last', { afterColumnId: 'c1' }],
      ['add', { name: 'Released' }],
    ]),
  )
})

test('deleting a column that has tasks explains why it cannot be done', async () => {
  const user = openApp(`${boardPage}/settings`, {
    ...inProject('Owner'),
    [`DELETE ${api}/projects/p1/columns/c1`]: () => json({ detail: 'This column still has tasks. Move or delete them first.' }, 409),
  })

  await user.click(await screen.findByRole('button', { name: 'Delete To do' }))
  await user.click(screen.getByRole('button', { name: 'Yes, delete' }))

  expect(await screen.findByRole('alert')).toHaveTextContent('This column still has tasks.')
})

test('archiving asks first and returns to the board', async () => {
  let archived = false
  const archive = vi.fn(() => {
    archived = true
    return noContent()
  })
  const user = openApp(`${boardPage}/settings`, {
    ...inProject('Owner'),
    [`GET ${api}/projects/p1`]: () => json(board({ isArchived: archived })),
    [`POST ${api}/projects/p1/archive`]: archive,
  })

  await user.click(await screen.findByRole('button', { name: 'Archive project' }))
  expect(archive).not.toHaveBeenCalled()
  await user.click(screen.getByRole('button', { name: 'Yes, archive' }))

  expect(await column('To do')).toBeDefined()
  expect(archive).toHaveBeenCalledOnce()
})

test('members have no project settings', async () => {
  openApp(`${boardPage}/settings`, inProject('Member'))

  expect(await column('To do')).toBeDefined()
  expect(screen.queryByRole('button', { name: 'Archive project' })).not.toBeInTheDocument()
})

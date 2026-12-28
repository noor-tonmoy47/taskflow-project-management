import { screen, waitFor, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { json, openApp } from '../test-app'
import { api, board, boardPage, card, column, details, inProject, members, taskPage } from './test-project'
import type { TaskCard } from './useProjects'

const other: TaskCard = { ...card, id: 't2', title: 'Send invites', assigneeId: null, labels: ['travel'], version: 1 }
const done: TaskCard = { ...card, id: 't3', title: 'Pick a date', assigneeId: 'ada', labels: ['Events'], version: 1 }
/** To do: Book the venue, Send invites. Done: Pick a date. */
const busyBoard = () => {
  const shown = board()
  shown.columns[0]?.tasks.push(other)
  shown.columns[2]?.tasks.push(done)
  return shown
}
const titles = async (name: string) => (await column(name)).queryAllByRole('listitem').map((item) => within(item).getByRole('link').textContent)
const placeOptions = () => within(screen.getByLabelText('Place')).getAllByRole('option').map((option) => option.textContent)

test('a task can be moved without dragging, and unsaved text stays', async () => {
  let moved = false
  const move = vi.fn<(body: unknown) => Response>(() => {
    moved = true
    return json({ version: 4 })
  })
  const save = vi.fn<(body: unknown) => Response>(() => json({ ...details, version: 5 }))
  const user = openApp(taskPage, {
    ...inProject('Member'),
    [`GET ${api}/projects/p1`]: () => {
      const shown = busyBoard()
      if (moved) shown.columns[2]?.tasks.push(...(shown.columns[0]?.tasks.splice(0, 1) ?? []))
      return json(shown)
    },
    [`GET ${api}/projects/p1/tasks/t1`]: () => json(moved ? { ...details, columnId: 'c3', version: 4 } : details),
    [`PUT ${api}/projects/p1/tasks/t1/position`]: move,
    [`PUT ${api}/projects/p1/tasks/t1`]: save,
  })

  await user.type(await screen.findByLabelText('Title'), ' today')
  expect(screen.getByLabelText('Column')).toHaveDisplayValue('To do')
  expect(screen.getByLabelText('Place')).toHaveDisplayValue('First')
  expect(placeOptions()).toEqual(['First', 'After Send invites'])
  await user.selectOptions(screen.getByLabelText('Column'), 'Done')
  expect(screen.getByLabelText('Place')).toHaveDisplayValue('After Pick a date')
  await user.click(screen.getByRole('button', { name: 'Move task' }))

  expect(await screen.findByText('Moved to Done.')).toBeInTheDocument()
  expect(move).toHaveBeenCalledExactlyOnceWith({ columnId: 'c3', afterTaskId: 't3', version: 3 })
  expect(screen.getByLabelText('Title')).toHaveValue('Book the venue today')
  expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  await user.click(screen.getByRole('button', { name: 'Save task' }))

  expect(await titles('Done')).toEqual(['Pick a date', 'Book the venue'])
  expect(save).toHaveBeenCalledWith(expect.objectContaining({ title: 'Book the venue today', version: 4 }))
})

test('a refused move says why', async () => {
  const user = openApp(taskPage, {
    ...inProject('Member', busyBoard()),
    [`PUT ${api}/projects/p1/tasks/t1/position`]: () => json({ detail: 'Someone else changed the board.' }, 409),
  })

  await user.selectOptions(await screen.findByLabelText('Column'), 'Done')
  await user.click(screen.getByRole('button', { name: 'Move task' }))

  expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed the board.')
  expect(screen.queryByText('Moved to Done.')).not.toBeInTheDocument()
})

test('a viewer sees which column a task is in but cannot move it', async () => {
  openApp(taskPage, inProject('Viewer', busyBoard()))

  expect(await screen.findByText('To do')).toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Move task' })).not.toBeInTheDocument()
})

test('the board can be filtered by title, assignee and label', async () => {
  const user = openApp(boardPage, inProject('Viewer', busyBoard()))

  expect(await titles('To do')).toEqual(['Book the venue', 'Send invites'])
  await user.type(screen.getByLabelText('Title contains'), 'VENUE')
  await waitFor(async () => expect(await titles('To do')).toEqual(['Book the venue']))
  expect(await titles('Done')).toEqual([])
  expect(screen.getByText('Showing 1 of 3 tasks')).toBeInTheDocument()

  await user.click(screen.getByRole('button', { name: 'Clear filters' }))
  await waitFor(async () => expect(await titles('To do')).toHaveLength(2))
  expect(screen.getByLabelText('Title contains')).toHaveValue('')
  expect(screen.queryByText(/^Showing/)).not.toBeInTheDocument()

  await user.selectOptions(screen.getByLabelText('Label'), 'events')
  await waitFor(async () => expect(await titles('To do')).toEqual(['Book the venue']))
  expect(await titles('Done')).toEqual(['Pick a date'])

  await user.selectOptions(screen.getByLabelText('Assignee'), 'Ada Lovelace')
  await waitFor(async () => expect(await titles('To do')).toEqual([]))
  expect(await titles('Done')).toEqual(['Pick a date'])

  await user.selectOptions(screen.getByLabelText('Label'), 'Any label')
  await user.selectOptions(screen.getByLabelText('Assignee'), 'Nobody')
  await waitFor(async () => expect(await titles('To do')).toEqual(['Send invites']))
})

test('filters survive a visit to a task', async () => {
  const user = openApp(`${boardPage}?label=events`, inProject('Member', busyBoard()))

  await user.click(await screen.findByRole('link', { name: 'Book the venue' }))
  await screen.findByLabelText('Title')
  await user.click(screen.getByRole('link', { name: 'Board' }))

  expect(await titles('To do')).toEqual(['Book the venue'])
  expect(screen.getByLabelText('Label')).toHaveDisplayValue('events')
})

test('a filter for something no longer on the board is ignored', async () => {
  openApp(`${boardPage}?label=gone&assignee=nobody-we-know`, inProject('Viewer', busyBoard()))

  await screen.findByRole('option', { name: members[1]?.displayName })
  expect(await titles('To do')).toEqual(['Book the venue', 'Send invites'])
  expect(screen.queryByText(/^Showing/)).not.toBeInTheDocument()
})

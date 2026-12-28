import { screen, within } from '@testing-library/react'
import { ada, json, signedIn } from '../test-app'
import type { Board, TaskCard } from './useProjects'

export const members = [
  { userId: ada.id, displayName: ada.displayName, email: ada.email, role: 'Owner' },
  { userId: 'grace', displayName: 'Grace Hopper', email: 'grace@example.com', role: 'Member' },
]
export const card: TaskCard = {
  id: 't1', title: 'Book the venue', assigneeId: 'grace', priority: 'High', dueDate: '2027-01-15', labels: ['events'], version: 3,
}
export const details = { ...card, columnId: 'c1', description: 'Room for 40' }
export const board = (changes: Partial<Board> = {}): Board => ({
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

export const api = '/api/workspaces/w1'
export const boardPage = '/workspaces/w1/projects/p1'
export const taskPage = `${boardPage}/tasks/t1`
export const inProject = (role: string, shown = board()) => ({
  ...signedIn,
  [`GET ${api}`]: () => json({ id: 'w1', name: 'Apollo', role }),
  [`GET ${api}/members`]: () => json(members),
  [`GET ${api}/projects`]: () => json([{ id: 'p1', name: 'Launch', isArchived: shown.isArchived }]),
  [`GET ${api}/projects/p1`]: () => json(shown),
  [`GET ${api}/projects/p1/tasks/t1`]: () => json(details),
})

export const column = async (name: string) => within(await screen.findByRole('region', { name }))

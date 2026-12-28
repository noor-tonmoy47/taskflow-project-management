import { expect, test } from 'vitest'
import { placeOf, withMove } from './board'
import type { Board } from './useProjects'

const task = (id: string) => ({ id, title: id, assigneeId: null, priority: 'Medium' as const, dueDate: null, labels: [], version: 1 })
const board: Board = {
  id: 'p1',
  name: 'Launch',
  isArchived: false,
  columns: [
    { id: 'left', name: 'Left', tasks: ['a', 'b', 'c'].map(task) },
    { id: 'right', name: 'Right', tasks: ['x'].map(task) },
    { id: 'empty', name: 'Empty', tasks: [] },
  ],
}
const order = ({ columns }: Board) => columns.map(({ tasks }) => tasks.map(({ id }) => id).join(''))

test.each([
  ['to the top of its column', { taskId: 'c', columnId: 'left', afterTaskId: null }, ['cab', 'x', '']],
  ['down in its column', { taskId: 'a', columnId: 'left', afterTaskId: 'b' }, ['bac', 'x', '']],
  ['to the bottom of another column', { taskId: 'a', columnId: 'right', afterTaskId: 'x' }, ['bc', 'xa', '']],
  ['to an empty column', { taskId: 'b', columnId: 'empty', afterTaskId: null }, ['ac', 'x', 'b']],
])('a task moves %s', (_, move, expected) => {
  const moved = withMove(board, move)

  expect(order(moved)).toEqual(expected)
  expect(placeOf(moved.columns, move.taskId)).toEqual({ columnId: move.columnId, afterTaskId: move.afterTaskId })
})

test('a move that no longer fits the board changes nothing', () => {
  expect(withMove(board, { taskId: 'gone', columnId: 'left', afterTaskId: null })).toBe(board)
  expect(withMove(board, { taskId: 'a', columnId: 'gone', afterTaskId: null })).toBe(board)
  expect(withMove(board, { taskId: 'a', columnId: 'right', afterTaskId: 'b' })).toBe(board)
})

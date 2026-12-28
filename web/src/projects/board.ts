import type { Board, BoardColumn } from './useProjects'

/** A place in a column: right after another task, or first when there is none. */
export interface Place {
  columnId: string
  afterTaskId: string | null
}

export interface Move extends Place {
  taskId: string
  /** The version the task got from this move, once it is saved. */
  version?: number
}

export const findTask = (columns: BoardColumn[], taskId: string) =>
  columns.flatMap(({ tasks }) => tasks).find(({ id }) => id === taskId)

export function placeOf(columns: BoardColumn[], taskId: string): Place | undefined {
  const column = columns.find(({ tasks }) => tasks.some(({ id }) => id === taskId))
  if (!column) return undefined
  const index = column.tasks.findIndex(({ id }) => id === taskId)
  return { columnId: column.id, afterTaskId: column.tasks[index - 1]?.id ?? null }
}

/** The board after a move, or the same board when the move no longer fits it. */
export function withMove(board: Board, { taskId, columnId, afterTaskId, version }: Move): Board {
  const task = findTask(board.columns, taskId)
  const target = board.columns.find(({ id }) => id === columnId)
  if (!task || !target || (afterTaskId && !target.tasks.some(({ id }) => id === afterTaskId))) return board

  const columns = board.columns.map((column) => {
    const tasks = column.tasks.filter(({ id }) => id !== taskId)
    if (column.id === columnId) {
      const index = tasks.findIndex(({ id }) => id === afterTaskId) + 1 // 0 when it goes first
      tasks.splice(index, 0, { ...task, version: version ?? task.version })
    }
    return { ...column, tasks }
  })
  return { ...board, columns }
}

/** The labels used on a board. Spellings that differ only in capitals count as one label. */
export function labelsOn({ columns }: Board) {
  const labels = new Map<string, string>()
  for (const label of columns.flatMap(({ tasks }) => tasks.flatMap((task) => task.labels))) {
    const key = label.toLowerCase()
    if (!labels.has(key)) labels.set(key, label)
  }
  return [...labels.values()].sort((a, b) => a.localeCompare(b))
}

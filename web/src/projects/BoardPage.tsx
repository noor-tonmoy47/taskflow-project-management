import { useDraggable, useDroppable } from '@dnd-kit/core'
import { useCallback, useState, type ReactNode } from 'react'
import { Link, useLocation } from 'react-router'
import { ErrorMessage, Field, Form } from '../Field'
import { usePageTitle } from '../usePageTitle'
import type { Place } from './board'
import { DragArea } from './DragArea'
import { Filters, matches, useFilter } from './Filters'
import { formatDate } from './format'
import {
  useAssigneeName,
  useCreateTask,
  useMoveTask,
  usePendingMoves,
  useProject,
  type BoardColumn,
  type TaskCard,
} from './useProjects'

export function BoardPage() {
  const { workspace, board } = useProject()
  const assigneeName = useAssigneeName(workspace.id)
  const [moveError, setMoveError] = useState<Error | null>(null)
  const move = useMoveTask(workspace.id, board.id, setMoveError)
  const { columns } = usePendingMoves(workspace.id, board)
  const filter = useFilter()
  const canEdit = workspace.role !== 'Viewer' && !board.isArchived
  usePageTitle(board.name)

  if (columns.length === 0) return <p className="lede">This board has no columns. An Owner or Admin can add them in the project settings.</p>

  const shown = columns.map((column) => ({ ...column, tasks: column.tasks.filter((task) => matches(task, filter)) }))
  const count = (list: BoardColumn[]) => list.reduce((sum, { tasks }) => sum + tasks.length, 0)
  const text = (task: TaskCard, title: ReactNode) => <CardText task={task} title={title} assignee={assigneeName(task.assigneeId)} />

  return (
    <>
      <Filters filter={filter} shown={count(shown)} total={count(columns)} />
      <ErrorMessage error={moveError} />
      <DragArea
        columns={shown}
        onMove={(to) => {
          setMoveError(null)
          move.mutate(to)
        }}
        heldCard={(task) => <div className="card task-card card-held">{text(task, <strong>{task.title}</strong>)}</div>}
      >
        <div className="board board-live">
          {shown.map((column) => (
            <Column key={column.id} column={column} footer={canEdit && <AddTask workspaceId={workspace.id} projectId={board.id} column={column} />}>
              {column.tasks.map((task) => (
                <Card key={task.id} task={task} columnId={column.id} canMove={canEdit}>{text(task, <TaskLink task={task} />)}</Card>
              ))}
            </Column>
          ))}
        </div>
      </DragArea>
    </>
  )
}

function Column({ column, footer, children }: { column: BoardColumn; footer: ReactNode; children: ReactNode }) {
  const first: Place = { columnId: column.id, afterTaskId: null }
  const { setNodeRef, isOver } = useDroppable({ id: column.id, data: first })
  return (
    <section ref={setNodeRef} className="column" aria-label={column.name}>
      <h3>{column.name}</h3>
      <ul className={isOver ? 'drop-first' : undefined}>{children}</ul>
      {footer}
    </section>
  )
}

function Card({ task, columnId, canMove, children }: { task: TaskCard; columnId: string; canMove: boolean; children: ReactNode }) {
  const after: Place = { columnId, afterTaskId: task.id }
  const { setNodeRef: setDragRef, listeners, isDragging } = useDraggable({ id: task.id, disabled: !canMove })
  const { setNodeRef: setDropRef, isOver } = useDroppable({ id: task.id, data: after })
  const ref = useCallback(
    (node: HTMLLIElement | null) => {
      setDragRef(node)
      setDropRef(node)
    },
    [setDragRef, setDropRef],
  )
  const classes = ['card task-card', canMove && 'card-movable', isDragging && 'card-lifted', isOver && 'drop-after']
  return <li ref={ref} className={classes.filter(Boolean).join(' ')} {...listeners}>{children}</li>
}

function TaskLink({ task }: { task: TaskCard }) {
  const { search } = useLocation()
  return <Link to={{ pathname: `tasks/${task.id}`, search }}>{task.title}</Link>
}

function CardText({ task, title, assignee }: { task: TaskCard; title: ReactNode; assignee?: string }) {
  return (
    <>
      {title}
      {task.priority !== 'Medium' && <span className={`priority priority-${task.priority.toLowerCase()}`}>{task.priority} priority</span>}
      {task.labels.length > 0 && (
        <span className="labels">{task.labels.map((label) => <span key={label} className="label">{label}</span>)}</span>
      )}
      {(assignee || task.dueDate) && (
        <span className="task-meta">
          <span>{assignee}</span>
          {task.dueDate && <span>Due {formatDate(task.dueDate)}</span>}
        </span>
      )}
    </>
  )
}

function AddTask({ workspaceId, projectId, column }: { workspaceId: string; projectId: string; column: BoardColumn }) {
  const create = useCreateTask(workspaceId, projectId, column.id)
  const [title, setTitle] = useState('')
  return (
    <Form className="add-task" error={create.error} onSubmit={() => create.mutate(title, { onSuccess: () => setTitle('') })}>
      <ErrorMessage error={create.error} />
      <Field
        name="title"
        label="New task"
        aria-label={`New task in ${column.name}`}
        autoComplete="off"
        value={title}
        onChange={(event) => setTitle(event.target.value)}
        error={create.error}
      />
      <button type="submit" className="button button-quiet" aria-label={`Add task to ${column.name}`} disabled={create.isPending}>
        Add task
      </button>
    </Form>
  )
}

import { useState } from 'react'
import { Link } from 'react-router'
import { ErrorMessage, Field, Form } from '../Field'
import { usePageTitle } from '../usePageTitle'
import { formatDate } from './format'
import { useAssigneeName, useCreateTask, useProject, type BoardColumn, type TaskCard } from './useProjects'

export function BoardPage() {
  const { workspace, board } = useProject()
  const assigneeName = useAssigneeName(workspace.id)
  const canEdit = workspace.role !== 'Viewer' && !board.isArchived
  usePageTitle(board.name)

  if (board.columns.length === 0) return <p className="lede">This board has no columns. An Owner or Admin can add them in the project settings.</p>

  return (
    <div className="board board-live">
      {board.columns.map((column) => (
        <section key={column.id} className="column" aria-label={column.name}>
          <h3>{column.name}</h3>
          <ul>
            {column.tasks.map((task) => <Card key={task.id} task={task} assignee={assigneeName(task.assigneeId)} />)}
          </ul>
          {canEdit && <AddTask workspaceId={workspace.id} projectId={board.id} column={column} />}
        </section>
      ))}
    </div>
  )
}

function Card({ task, assignee }: { task: TaskCard; assignee?: string }) {
  return (
    <li className="card task-card">
      <Link to={`tasks/${task.id}`}>{task.title}</Link>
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
    </li>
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

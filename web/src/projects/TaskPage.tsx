import { useState } from 'react'
import { useLocation, useNavigate, useParams } from 'react-router'
import { ApiError } from '../api/request'
import { ErrorMessage, Field, Form, SelectField, TextAreaField } from '../Field'
import { usePageTitle } from '../usePageTitle'
import { ConfirmButton } from '../workspaces/ConfirmButton'
import { useMembers, type Member } from '../workspaces/useWorkspaces'
import { formatDate } from './format'
import { LabelsField, splitLabels } from './LabelsField'
import { MoveForm } from './MoveForm'
import { useAssigneeName, useDeleteTask, useEditTask, useProject, useTask, type TaskDetails, type TaskForm } from './useProjects'

export function TaskPage() {
  const { workspace, board } = useProject()
  const { taskId = '' } = useParams()
  const { data: task, error, refetch } = useTask(workspace.id, board.id, taskId)
  const members = useMembers(workspace.id)
  usePageTitle(task?.title)

  if (error instanceof ApiError && error.status === 404) {
    return (
      <>
        <h3>This task isn’t available</h3>
        <p className="lede">Someone may have deleted it. Go back to the board to see what is there now.</p>
      </>
    )
  }
  // The form needs the members first: without their options, the assignee would look like nobody and be saved that way.
  if (!task || !members.data) return <ErrorMessage error={error ?? members.error} />

  return (
    <>
      <h3 className="task-title">{task.title}</h3>
      {workspace.role === 'Viewer' || board.isArchived
        ? <TaskFacts task={task} />
        : <TaskEditor key={task.id} task={task} members={members.data} onRefused={() => void refetch()} />}
    </>
  )
}

function TaskFacts({ task }: { task: TaskDetails }) {
  const column = useProject().board.columns.find(({ id }) => id === task.columnId)
  return <Facts facts={[...useFacts(task), { field: 'columnId', label: 'Column', value: column?.name }]} />
}

interface Fact {
  field: keyof TaskDetails
  label: string
  value?: string
}

/** The fields of the edit form as people read them. */
function useFacts(task: TaskDetails): Fact[] {
  const assigneeName = useAssigneeName(useProject().workspace.id)
  return [
    { field: 'title', label: 'Title', value: task.title },
    { field: 'description', label: 'Description', value: task.description || 'None' },
    { field: 'assigneeId', label: 'Assignee', value: task.assigneeId ? assigneeName(task.assigneeId) : 'Nobody' },
    { field: 'priority', label: 'Priority', value: task.priority },
    { field: 'dueDate', label: 'Due date', value: task.dueDate ? formatDate(task.dueDate) : 'None' },
    { field: 'labels', label: 'Labels', value: task.labels.join(', ') || 'None' },
  ]
}

function Facts({ facts }: { facts: Fact[] }) {
  return (
    <dl className="facts">
      {facts.map(({ field, label, value }) => (
        <div key={field}>
          <dt>{label}</dt>
          <dd>{value}</dd>
        </div>
      ))}
    </dl>
  )
}

interface TaskEditorProps {
  /** The latest version known, which can become newer than the one the form started from. */
  task: TaskDetails
  members: Member[]
  onRefused: () => void
}

function TaskEditor({ task, members, onRefused }: TaskEditorProps) {
  const { workspace, board } = useProject()
  const edit = useEditTask(workspace.id, board.id, task.id)
  const remove = useDeleteTask(workspace.id, board.id, task.id)
  const navigate = useNavigate()
  const { search } = useLocation()
  const [start, setStart] = useState(task)
  const [restarted, setRestarted] = useState(false)
  const changed = useFacts(task).filter(({ field }) => String(task[field]) !== String(start[field]))
  const isOutdated = changed.length > 0
  const hasLeft = start.assigneeId && !members.some((member) => member.userId === start.assigneeId)
  const toBoard = () => void navigate({ pathname: '..', search })

  function save(values: Record<string, string>) {
    const body: TaskForm = {
      title: values.title ?? '',
      description: values.description ?? '',
      assigneeId: values.assigneeId || null,
      priority: values.priority as TaskForm['priority'],
      dueDate: values.dueDate || null,
      labels: splitLabels(values.labels ?? ''),
      // When this is newer than the form, the notice below has shown what saving will replace.
      version: task.version,
    }
    edit.mutate(body, { onSuccess: toBoard, onError: onRefused })
  }

  function takeCurrentVersion() {
    edit.reset()
    setStart(task)
    setRestarted(true)
  }

  return (
    <>
      {isOutdated && (
        <div className="notice" role="alert">
          <p><strong>Someone else changed this task while you were editing.</strong></p>
          <p>Your text is still in the form. This is what they changed:</p>
          <Facts facts={changed} />
          <button type="button" className="button button-quiet" onClick={takeCurrentVersion}>Use the current version</button>
        </div>
      )}
      {/* A new key fills the form again, from the version that was just chosen. */}
      <Form key={start.version} className="task-form" error={edit.error} onSubmit={save}>
        {!isOutdated && <ErrorMessage error={edit.error} />}
        <Field name="title" label="Title" autoComplete="off" autoFocus={restarted} defaultValue={start.title} error={edit.error} />
        <TextAreaField name="description" label="Description" rows={6} defaultValue={start.description} error={edit.error} />
        <SelectField name="assigneeId" label="Assignee" defaultValue={start.assigneeId ?? ''} error={edit.error}>
          <option value="">Nobody</option>
          {hasLeft && <option value={start.assigneeId ?? ''}>Former member</option>}
          {members.map((member) => <option key={member.userId} value={member.userId}>{member.displayName}</option>)}
        </SelectField>
        <SelectField name="priority" label="Priority" defaultValue={start.priority} error={edit.error}>
          <option>Low</option>
          <option>Medium</option>
          <option>High</option>
        </SelectField>
        <Field name="dueDate" label="Due date" type="date" defaultValue={start.dueDate ?? ''} error={edit.error} />
        <LabelsField labels={start.labels} error={edit.error} />
        <button type="submit" className="button" disabled={edit.isPending}>{isOutdated ? 'Save my version' : 'Save task'}</button>
      </Form>
      <MoveForm taskId={task.id} />
      <ErrorMessage error={remove.error} />
      <div>
        <ConfirmButton
          label="Delete task"
          question="Delete this task? This cannot be undone."
          confirm="Yes, delete"
          disabled={remove.isPending}
          onConfirm={() => remove.mutate(undefined, { onSuccess: toBoard })}
        />
      </div>
    </>
  )
}

import { useRef, useState } from 'react'
import { useSearchParams } from 'react-router'
import { Field, SelectField } from '../Field'
import { useMembers } from '../workspaces/useWorkspaces'
import { labelsOn } from './board'
import { useProject, type TaskCard } from './useProjects'

const nobody = 'nobody'

export interface Filter {
  title: string
  /** A user ID, or `nobody`. Empty for anyone. */
  assignee: string
  /** In lower case. Empty for any label. */
  label: string
}

/** The filter in the address. A value that is no longer a choice, such as someone who has left, is ignored. */
export function useFilter(): Filter {
  const { workspace, board } = useProject()
  const { data: members = [] } = useMembers(workspace.id)
  const [params] = useSearchParams()
  const chosen = (name: string, choices: string[]) => choices.find((choice) => choice === params.get(name)) ?? ''
  return {
    title: params.get('title') ?? '',
    assignee: chosen('assignee', [nobody, ...members.map(({ userId }) => userId)]),
    label: chosen('label', labelsOn(board).map((label) => label.toLowerCase())),
  }
}

export const matches = (task: TaskCard, { title, assignee, label }: Filter) =>
  task.title.toLowerCase().includes(title.trim().toLowerCase()) &&
  (!assignee || (task.assigneeId ?? nobody) === assignee) &&
  (!label || task.labels.some((other) => other.toLowerCase() === label))

export function Filters({ filter, shown, total }: { filter: Filter; shown: number; total: number }) {
  const { workspace, board } = useProject()
  const { data: members = [] } = useMembers(workspace.id)
  const [, setParams] = useSearchParams()
  // The address can lag behind fast typing, so the text field keeps its own value.
  const [title, setTitle] = useState(filter.title)
  const titleInput = useRef<HTMLInputElement>(null)
  const isFiltered = Object.values(filter).some(Boolean)

  function apply(change: Partial<Filter>) {
    const values = Object.entries({ ...filter, title, ...change }).filter(([, value]) => value)
    setParams(Object.fromEntries(values) as Record<string, string>, { replace: true })
  }

  function changeTitle(value: string) {
    setTitle(value)
    apply({ title: value })
  }

  function clear() {
    setTitle('')
    setParams({}, { replace: true })
    titleInput.current?.focus() // This button is about to disappear.
  }

  return (
    <div className="filters" role="search" aria-label="Filter tasks">
      <Field
        ref={titleInput}
        name="title"
        label="Title contains"
        autoComplete="off"
        value={title}
        onChange={(event) => changeTitle(event.target.value)}
      />
      <SelectField name="assignee" label="Assignee" value={filter.assignee} onChange={(event) => apply({ assignee: event.target.value })}>
        <option value="">Anyone</option>
        <option value={nobody}>Nobody</option>
        {members.map((member) => <option key={member.userId} value={member.userId}>{member.displayName}</option>)}
      </SelectField>
      <SelectField name="label" label="Label" value={filter.label} onChange={(event) => apply({ label: event.target.value })}>
        <option value="">Any label</option>
        {labelsOn(board).map((label) => <option key={label} value={label.toLowerCase()}>{label}</option>)}
      </SelectField>
      <p role="status">{isFiltered && `Showing ${shown} of ${total} tasks`}</p>
      {isFiltered && <button type="button" className="button button-quiet" onClick={clear}>Clear filters</button>}
    </div>
  )
}

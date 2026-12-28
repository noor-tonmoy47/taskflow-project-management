import { useState } from 'react'
import { ErrorMessage, Form, SelectField } from '../Field'
import { placeOf, type Place } from './board'
import { useMoveTask, useProject } from './useProjects'

/** Moves a task without dragging. */
export function MoveForm({ taskId }: { taskId: string }) {
  const { workspace, board } = useProject()
  const move = useMoveTask(workspace.id, board.id)
  const [choice, setChoice] = useState<Place>()
  const others = (columnId: string) =>
    board.columns.find(({ id }) => id === columnId)?.tasks.filter(({ id }) => id !== taskId) ?? []
  const here = placeOf(board.columns, taskId)
  if (!here) return null

  // Someone else can remove what was chosen before it is used.
  const isPossible =
    choice &&
    board.columns.some(({ id }) => id === choice.columnId) &&
    (!choice.afterTaskId || others(choice.columnId).some(({ id }) => id === choice.afterTaskId))
  const place = isPossible ? choice : here
  const isHere = place.columnId === here.columnId && place.afterTaskId === here.afterTaskId
  const movedTo = board.columns.find(({ id }) => id === move.variables?.columnId)

  function choose(columnId: string, afterTaskId: string | null) {
    move.reset()
    setChoice({ columnId, afterTaskId })
  }

  return (
    <section className="stack" aria-labelledby="move">
      <h4 id="move">Move</h4>
      <Form className="move-form" onSubmit={() => move.mutate({ taskId, ...place }, { onSuccess: () => setChoice(undefined) })}>
        <ErrorMessage error={move.error} />
        <SelectField
          name="columnId"
          label="Column"
          value={place.columnId}
          onChange={({ target }) => choose(target.value, target.value === here.columnId ? here.afterTaskId : (others(target.value).at(-1)?.id ?? null))}
        >
          {board.columns.map(({ id, name }) => <option key={id} value={id}>{name}</option>)}
        </SelectField>
        <SelectField
          name="afterTaskId"
          label="Place"
          value={place.afterTaskId ?? ''}
          onChange={({ target }) => choose(place.columnId, target.value || null)}
        >
          <option value="">First</option>
          {others(place.columnId).map(({ id, title }) => <option key={id} value={id}>After {title}</option>)}
        </SelectField>
        <button type="submit" className="button" disabled={isHere || move.isPending}>Move task</button>
        <p role="status">{move.isSuccess && movedTo && `Moved to ${movedTo.name}.`}</p>
      </Form>
    </section>
  )
}

import { useState } from 'react'
import { Navigate } from 'react-router'
import { ErrorMessage, Field, Form } from '../Field'
import { usePageTitle } from '../usePageTitle'
import { ConfirmButton } from '../workspaces/ConfirmButton'
import { manageableRoles } from '../workspaces/useWorkspaces'
import {
  useAddColumn,
  useArchiveProject,
  useDeleteColumn,
  useMoveColumn,
  useProject,
  useRenameColumn,
  useRenameProject,
} from './useProjects'

export function ProjectSettingsPage() {
  const { workspace, board } = useProject()
  const rename = useRenameProject(workspace.id, board.id)
  const addColumn = useAddColumn(workspace.id, board.id)
  const archive = useArchiveProject(workspace.id, board.id)
  const [newColumn, setNewColumn] = useState('')
  usePageTitle(`Settings for ${board.name}`)

  if (manageableRoles(workspace.role).length === 0 || board.isArchived) return <Navigate to=".." replace />

  return (
    <>
      <section className="stack setting" aria-labelledby="rename">
        <h3 id="rename">Name</h3>
        <Form className="inline-form" error={rename.error} onSubmit={({ name = '' }) => rename.mutate(name)}>
          <ErrorMessage error={rename.error} />
          <Field name="name" label="Project name" autoComplete="off" defaultValue={board.name} error={rename.error} />
          <button type="submit" className="button" disabled={rename.isPending}>Save name</button>
          <p role="status">{rename.isSuccess && 'Name saved.'}</p>
        </Form>
      </section>
      <section className="stack setting" aria-labelledby="columns">
        <h3 id="columns">Columns</h3>
        <p className="lede">The first column is on the left of the board. Only an empty column can be deleted.</p>
        <ol className="rows">
          {board.columns.map((column, index) => <ColumnRow key={column.id} index={index} />)}
        </ol>
        <Form
          className="inline-form"
          error={addColumn.error}
          onSubmit={() => addColumn.mutate(newColumn, { onSuccess: () => setNewColumn('') })}
        >
          <ErrorMessage error={addColumn.error} />
          <Field
            name="name"
            label="New column"
            autoComplete="off"
            value={newColumn}
            onChange={(event) => setNewColumn(event.target.value)}
            error={addColumn.error}
          />
          <button type="submit" className="button" disabled={addColumn.isPending}>Add column</button>
        </Form>
      </section>
      <section className="stack setting" aria-labelledby="archive">
        <h3 id="archive">Archive this project</h3>
        <p className="lede">Everyone can still see an archived project, but nobody can change it. You can restore it at any time.</p>
        <ErrorMessage error={archive.error} />
        <div>
          <ConfirmButton
            label="Archive project"
            question="Archive this project?"
            confirm="Yes, archive"
            disabled={archive.isPending}
            onConfirm={() => archive.mutate(undefined)}
          />
        </div>
      </section>
    </>
  )
}

function ColumnRow({ index }: { index: number }) {
  const { workspace, board } = useProject()
  const { id = '', name = '' } = board.columns[index] ?? {}
  const rename = useRenameColumn(workspace.id, board.id, id)
  const move = useMoveColumn(workspace.id, board.id, id)
  const remove = useDeleteColumn(workspace.id, board.id, id)

  return (
    <li className="row">
      <Form className="row-form" error={rename.error} onSubmit={({ name = '' }) => rename.mutate(name)}>
        <Field name="name" label={`Name of ${name}`} autoComplete="off" defaultValue={name} error={rename.error} />
        <button type="submit" className="button button-quiet" aria-label={`Save name of ${name}`} disabled={rename.isPending}>Save</button>
      </Form>
      <button
        type="button"
        className="button button-quiet"
        aria-label={`Move up ${name}`}
        disabled={index === 0}
        onClick={() => move.mutate(board.columns[index - 2]?.id ?? null)}
      >
        Move up
      </button>
      <button
        type="button"
        className="button button-quiet"
        aria-label={`Move down ${name}`}
        disabled={index === board.columns.length - 1}
        onClick={() => move.mutate(board.columns[index + 1]?.id ?? null)}
      >
        Move down
      </button>
      <ConfirmButton
        label="Delete"
        name={`Delete ${name}`}
        question="Delete this column?"
        confirm="Yes, delete"
        disabled={remove.isPending}
        onConfirm={() => remove.mutate(undefined)}
      />
      <ErrorMessage error={rename.error ?? move.error ?? remove.error} />
    </li>
  )
}

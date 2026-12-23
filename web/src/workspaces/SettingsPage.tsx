import { useState } from 'react'
import { Navigate, useNavigate } from 'react-router'
import { ErrorMessage, Field, Form } from '../Field'
import { usePageTitle } from '../usePageTitle'
import { manageableRoles, useDeleteWorkspace, useRenameWorkspace, useWorkspace } from './useWorkspaces'

export function SettingsPage() {
  const { id, name, role } = useWorkspace()
  const rename = useRenameWorkspace(id)
  const remove = useDeleteWorkspace(id)
  const navigate = useNavigate()
  const [typed, setTyped] = useState('')
  usePageTitle(`Settings for ${name}`)

  if (manageableRoles(role).length === 0) return <Navigate to=".." replace />

  return (
    <>
      <section className="stack" aria-labelledby="rename">
        <h2 id="rename">Name</h2>
        <Form className="inline-form" error={rename.error} onSubmit={({ name = '' }) => rename.mutate(name)}>
          <ErrorMessage error={rename.error} />
          <Field name="name" label="Workspace name" autoComplete="off" defaultValue={name} error={rename.error} />
          <button type="submit" className="button" disabled={rename.isPending}>Save name</button>
          <p role="status">{rename.isSuccess && 'Name saved.'}</p>
        </Form>
      </section>
      {role === 'Owner' && (
        <section className="stack" aria-labelledby="delete">
          <h2 id="delete">Delete this workspace</h2>
          <p className="lede">Everyone loses access immediately. This cannot be undone.</p>
          <Form className="inline-form" onSubmit={() => remove.mutate(undefined, { onSuccess: () => void navigate('/') })}>
            <ErrorMessage error={remove.error} />
            <Field
              name="confirmation"
              label={`Type ${name} to confirm`}
              autoComplete="off"
              value={typed}
              onChange={(event) => setTyped(event.target.value)}
            />
            <button type="submit" className="button button-danger" disabled={typed !== name || remove.isPending}>
              Delete workspace
            </button>
          </Form>
        </section>
      )}
    </>
  )
}

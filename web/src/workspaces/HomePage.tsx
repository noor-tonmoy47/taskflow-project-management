import { Link, useNavigate } from 'react-router'
import { ErrorMessage, Field, Form } from '../Field'
import { usePageTitle } from '../usePageTitle'
import { useCreateWorkspace, useWorkspaces } from './useWorkspaces'

export function HomePage() {
  const { data: workspaces, error } = useWorkspaces()
  const create = useCreateWorkspace()
  const navigate = useNavigate()
  usePageTitle('Workspaces')

  if (error) return <ErrorMessage error={error} />
  if (!workspaces) return null
  const isFirst = workspaces.length === 0

  return (
    <>
      {isFirst ? (
        <>
          <h1>Create your first workspace</h1>
          <p className="lede">A workspace holds a team’s projects and the people who can see them. To join someone else’s, open the link they send you.</p>
        </>
      ) : (
        <>
          <h1>Your workspaces</h1>
          <ul className="column workspace-list">
            {workspaces.map(({ id, name, role }) => (
              <li key={id}>
                <Link to={`/workspaces/${id}`} className="card workspace-link">
                  <span className="workspace-name">{name}</span>
                  <span>{role}</span>
                </Link>
              </li>
            ))}
          </ul>
          <h2>Create another workspace</h2>
        </>
      )}
      <Form
        className="inline-form"
        error={create.error}
        onSubmit={({ name = '' }) =>
          create.mutate(name, { onSuccess: (workspace) => void navigate(`/workspaces/${workspace.id}`) })
        }
      >
        <ErrorMessage error={create.error} />
        <Field name="name" label="Workspace name" autoComplete="off" error={create.error} />
        <button type="submit" className="button" disabled={create.isPending}>Create workspace</button>
      </Form>
    </>
  )
}

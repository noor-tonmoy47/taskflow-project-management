import { Link, useNavigate } from 'react-router'
import { ErrorMessage, Field, Form } from '../Field'
import { usePageTitle } from '../usePageTitle'
import { manageableRoles, useWorkspace } from '../workspaces/useWorkspaces'
import { useCreateProject, useProjects } from './useProjects'

export function ProjectsPage() {
  const { id, name: workspaceName, role } = useWorkspace()
  const { data: projects, error } = useProjects(id)
  const create = useCreateProject(id)
  const navigate = useNavigate()
  const canManage = manageableRoles(role).length > 0
  usePageTitle(`Projects in ${workspaceName}`)

  if (error) return <ErrorMessage error={error} />
  if (!projects) return null
  const active = projects.filter((project) => !project.isArchived)
  const archived = projects.filter((project) => project.isArchived)

  return (
    <>
      {active.length > 0 && <ProjectList projects={active} />}
      {active.length === 0 && !canManage && (
        <p className="lede">There are no projects here yet. An Owner or Admin can create the first one.</p>
      )}
      {canManage && (
        <section className="stack" aria-labelledby="create">
          <h2 id="create">{projects.length === 0 ? 'Create your first project' : 'Create another project'}</h2>
          {projects.length === 0 && (
            <p className="lede">A project has its own board. It starts with three columns, which you can change.</p>
          )}
          <Form
            className="inline-form"
            error={create.error}
            onSubmit={({ name = '' }) =>
              create.mutate(name, { onSuccess: (project) => void navigate(`projects/${project.id}`) })
            }
          >
            <ErrorMessage error={create.error} />
            <Field name="name" label="Project name" autoComplete="off" error={create.error} />
            <button type="submit" className="button" disabled={create.isPending}>Create project</button>
          </Form>
        </section>
      )}
      {archived.length > 0 && (
        <section className="stack" aria-labelledby="archived">
          <h2 id="archived">Archived</h2>
          <ProjectList projects={archived} />
        </section>
      )}
    </>
  )
}

function ProjectList({ projects }: { projects: { id: string; name: string }[] }) {
  return (
    <ul className="column workspace-list">
      {projects.map(({ id, name }) => (
        <li key={id}>
          <Link to={`projects/${id}`} className="card workspace-link">
            <span className="workspace-name">{name}</span>
          </Link>
        </li>
      ))}
    </ul>
  )
}

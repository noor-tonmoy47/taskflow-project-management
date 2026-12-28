import { Link, NavLink, Outlet, useLocation, useParams } from 'react-router'
import { ApiError } from '../api/request'
import { ErrorMessage } from '../Field'
import { manageableRoles, useWorkspace } from '../workspaces/useWorkspaces'
import { useBoard, useRestoreProject } from './useProjects'

export function ProjectLayout() {
  const workspace = useWorkspace()
  const { projectId = '' } = useParams()
  const { search } = useLocation() // The board's filter, which its other pages carry along.
  const { data: board, error } = useBoard(workspace.id, projectId)
  const restore = useRestoreProject(workspace.id, projectId)
  const canManage = manageableRoles(workspace.role).length > 0

  if (error instanceof ApiError && error.status === 404) {
    return (
      <>
        <h2>This project isn’t available</h2>
        <p className="lede">Check the address, or find the project in the list.</p>
        <p><Link to={`/workspaces/${workspace.id}`}>Go to the projects</Link></p>
      </>
    )
  }
  if (!board) return <ErrorMessage error={error} />

  return (
    <>
      <div className="project-head">
        <h2>{board.name}</h2>
        <nav className="project-nav" aria-label="Project">
          <NavLink to={{ pathname: '.', search }} end>Board</NavLink>
          {canManage && !board.isArchived && <NavLink to={{ pathname: 'settings', search }}>Project settings</NavLink>}
        </nav>
      </div>
      <ErrorMessage error={error ?? restore.error} />
      {board.isArchived && (
        <div className="actions actions-middle">
          <p>This project is archived. You can look, but not change anything.</p>
          {canManage && (
            <button type="button" className="button button-quiet" disabled={restore.isPending} onClick={() => restore.mutate(undefined)}>
              Restore project
            </button>
          )}
        </div>
      )}
      <Outlet context={{ workspace, board }} />
    </>
  )
}

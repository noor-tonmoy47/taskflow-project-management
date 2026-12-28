import { Link, NavLink, Outlet, useMatch, useParams } from 'react-router'
import { ApiError } from '../api/request'
import { ErrorMessage } from '../Field'
import { manageableRoles, useWorkspaceDetails } from './useWorkspaces'

export function WorkspaceLayout() {
  const { id = '' } = useParams()
  const { data: workspace, error } = useWorkspaceDetails(id)
  const isInProject = useMatch('/workspaces/:id/projects/*') !== null

  if (error instanceof ApiError && error.status === 404) {
    return (
      <>
        <h1>This workspace isn’t available</h1>
        <p className="lede">It may have been deleted, or you may no longer be a member. Ask its owner if you need access.</p>
        <p><Link to="/">Go to your workspaces</Link></p>
      </>
    )
  }
  if (error) return <ErrorMessage error={error} />
  if (!workspace) return null

  return (
    <>
      <h1>{workspace.name}</h1>
      <nav className="tabs" aria-label="Workspace">
        <NavLink to="." end={!isInProject}>Projects</NavLink>
        <NavLink to="members">Members</NavLink>
        {manageableRoles(workspace.role).length > 0 && <NavLink to="settings">Settings</NavLink>}
      </nav>
      <Outlet context={workspace} />
    </>
  )
}

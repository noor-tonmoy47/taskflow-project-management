import { Link } from 'react-router'
import { usePageTitle } from '../usePageTitle'
import { manageableRoles, useWorkspace, type Role } from './useWorkspaces'

const abilities: Record<Role, string> = {
  Owner: 'You own this workspace and can manage everything in it.',
  Admin: 'You are an Admin. You can manage Members, Viewers and the workspace name.',
  Member: 'You are a Member. You will be able to create and move tasks.',
  Viewer: 'You are a Viewer. You can follow the work without changing it.',
}

export function OverviewPage() {
  const { name, role } = useWorkspace()
  usePageTitle(name)
  return (
    <>
      <p className="lede">{abilities[role]}</p>
      <h2>No boards yet</h2>
      <p className="lede">
        Boards are the next part of TaskFlow to be built.
        {manageableRoles(role).length > 0 && <> Until then, you can <Link to="members">invite your team</Link>.</>}
      </p>
    </>
  )
}

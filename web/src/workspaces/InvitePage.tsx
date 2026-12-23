import { Link, Navigate, useLocation, useNavigate } from 'react-router'
import type { User } from '../api/client'
import { ErrorMessage } from '../Field'
import { Logo } from '../Logo'
import { usePageTitle } from '../usePageTitle'
import { useAcceptInvitation, useInvitationPreview } from './useWorkspaces'

/** Opened from an invitation link, signed in or not. */
export function InvitePage({ user }: { user: User | null }) {
  const { hash } = useLocation()
  const token = hash.slice(1)
  const { data: invitation, error } = useInvitationPreview(token, user?.id)
  const accept = useAcceptInvitation()
  const navigate = useNavigate()
  const comeBack = { next: `/invite${hash}` }
  usePageTitle('Invitation')

  if (invitation?.joinedWorkspaceId) return <Navigate to={`/workspaces/${invitation.joinedWorkspaceId}`} replace />

  return (
    <main className="page">
      <Link to="/" className="bar-home" aria-label="TaskFlow home"><Logo /></Link>
      {error && (
        <>
          <h1>You can’t join with this link</h1>
          <p className="lede">{error.message}</p>
        </>
      )}
      {invitation && (
        <>
          <h1>Join {invitation.workspaceName}</h1>
          <p className="lede">{invitation.invitedBy} invited you to this workspace as {article(invitation.role)} {invitation.role}.</p>
          <ErrorMessage error={accept.error} />
          {user ? (
            <>
              <button
                type="button"
                className="button"
                disabled={accept.isPending}
                onClick={() => accept.mutate(token, { onSuccess: (joined) => void navigate(`/workspaces/${joined.id}`) })}
              >
                Join workspace
              </button>
              <p>You are signed in as {user.displayName}.</p>
            </>
          ) : (
            <div className="actions">
              <Link to="/register" state={comeBack} className="button">Create an account</Link>
              <Link to="/sign-in" state={comeBack} className="button button-quiet">Sign in</Link>
            </div>
          )}
        </>
      )}
    </main>
  )
}

const article = (role: string) => (role === 'Admin' ? 'an' : 'a')

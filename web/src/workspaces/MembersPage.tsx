import { useNavigate } from 'react-router'
import type { User } from '../api/client'
import { useCurrentUser } from '../auth/useAuth'
import { ErrorMessage } from '../Field'
import { usePageTitle } from '../usePageTitle'
import { ConfirmButton } from './ConfirmButton'
import { Invitations } from './Invitations'
import {
  manageableRoles,
  useChangeRole,
  useLeaveWorkspace,
  useMembers,
  useRemoveMember,
  useWorkspace,
  type Role,
} from './useWorkspaces'

export function MembersPage() {
  const { id, name, role } = useWorkspace()
  const user = useCurrentUser().data as User
  const members = useMembers(id)
  const changeRole = useChangeRole(id)
  const remove = useRemoveMember(id)
  const leave = useLeaveWorkspace(id)
  const navigate = useNavigate()
  const manageable = manageableRoles(role)
  usePageTitle(`Members of ${name}`)

  return (
    <>
      {manageable.length > 0 && <Invitations workspaceId={id} roles={manageable} />}
      <section className="stack" aria-labelledby="people">
        <h2 id="people">People</h2>
        <ErrorMessage error={members.error ?? changeRole.error ?? remove.error ?? leave.error} />
        <ul className="rows">
          {members.data?.map((member) => (
            <li key={member.userId} className="row">
              <span className="row-main">
                <strong>{member.displayName}</strong>
                <span className="row-detail">{member.email}</span>
              </span>
              {manageable.includes(member.role) && member.userId !== user.id ? (
                <>
                  <select
                    aria-label={`Role for ${member.displayName}`}
                    value={member.role}
                    disabled={changeRole.isPending}
                    onChange={(event) => changeRole.mutate({ userId: member.userId, role: event.target.value as Role })}
                  >
                    {manageable.map((option) => <option key={option}>{option}</option>)}
                  </select>
                  <ConfirmButton
                    label="Remove"
                    name={`Remove ${member.displayName}`}
                    question="Remove from this workspace?"
                    confirm="Yes, remove"
                    disabled={remove.isPending}
                    onConfirm={() => remove.mutate(member.userId)}
                  />
                </>
              ) : (
                <span>{member.role}</span>
              )}
            </li>
          ))}
        </ul>
      </section>
      {role !== 'Owner' && (
        <div>
          <ConfirmButton
            label="Leave workspace"
            question="Leave? You will need a new invitation to return."
            confirm="Yes, leave"
            disabled={leave.isPending}
            onConfirm={() => leave.mutate(user.id, { onSuccess: () => void navigate('/') })}
          />
        </div>
      )}
    </>
  )
}

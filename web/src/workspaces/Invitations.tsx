import { useState } from 'react'
import { ErrorMessage, Form } from '../Field'
import { useCreateInvitation, useInvitations, useRevokeInvitation, type Role } from './useWorkspaces'

const day = new Intl.DateTimeFormat('en-GB', { day: 'numeric', month: 'long' })

export function Invitations({ workspaceId, roles }: { workspaceId: string; roles: Role[] }) {
  const pending = useInvitations(workspaceId)
  const create = useCreateInvitation(workspaceId)
  const revoke = useRevokeInvitation(workspaceId)

  return (
    <section className="stack" aria-labelledby="invite">
      <h2 id="invite">Invite someone</h2>
      <p className="lede">Create a link and send it to one person. It works once, for 7 days.</p>
      <ErrorMessage error={create.error ?? revoke.error ?? pending.error} />
      <Form className="inline-form" onSubmit={({ role }) => create.mutate(role as Role)}>
        <div className="field">
          <label htmlFor="role">Role for the new person</label>
          <select id="role" name="role" defaultValue="Member">
            {roles.map((role) => <option key={role}>{role}</option>)}
          </select>
        </div>
        <button type="submit" className="button" disabled={create.isPending}>Create link</button>
      </Form>
      {create.data && <NewLink key={create.data.id} token={create.data.token} role={create.data.role} />}
      {pending.data && pending.data.length > 0 && (
        <>
          <h3>Unused links</h3>
          <ul className="rows">
            {pending.data.map((invitation) => (
              <li key={invitation.id} className="row">
                <span className="row-main">
                  <strong>{invitation.role}</strong>
                  <span className="row-detail">
                    Created by {invitation.createdBy}, works until {day.format(new Date(invitation.expiresAt))}
                  </span>
                </span>
                {roles.includes(invitation.role) && (
                  <button
                    type="button"
                    className="button button-quiet"
                    aria-label={`Cancel link for ${invitation.role}, created by ${invitation.createdBy}`}
                    disabled={revoke.isPending}
                    onClick={() => {
                      if (create.data?.id === invitation.id) create.reset()
                      revoke.mutate(invitation.id)
                    }}
                  >
                    Cancel link
                  </button>
                )}
              </li>
            ))}
          </ul>
        </>
      )}
    </section>
  )
}

function NewLink({ token, role }: { token: string; role: Role }) {
  const [copied, setCopied] = useState(false)
  // Browsers never send the part after # to a server, which keeps the token out of logs.
  const link = `${window.location.origin}/invite#${token}`
  return (
    <div className="new-link">
      <div className="field">
        <label htmlFor="new-link">Invitation link</label>
        <input id="new-link" readOnly value={link} aria-describedby="new-link-note" onFocus={(event) => event.target.select()} />
        <p id="new-link-note">Copy it now. For safety, it is not shown again. The first person to join with it gets the {role} role.</p>
      </div>
      <button
        type="button"
        className="button"
        onClick={() =>
          navigator.clipboard.writeText(link).then(
            () => setCopied(true),
            () => document.getElementById('new-link')?.focus(), // Copying is blocked, so select the link instead.
          )
        }
      >
        {copied ? 'Copied' : 'Copy link'}
      </button>
    </div>
  )
}

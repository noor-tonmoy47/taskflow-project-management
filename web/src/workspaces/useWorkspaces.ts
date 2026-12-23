import { useMutation, useQuery, useQueryClient, type QueryKey } from '@tanstack/react-query'
import { useOutletContext } from 'react-router'
import { api } from '../api/client'
import { send } from '../api/request'
import type { components } from '../api/schema'

export type Workspace = components['schemas']['WorkspaceSummary']
export type Member = components['schemas']['MemberSummary']
export type Role = components['schemas']['WorkspaceRole']

/** The roles someone may give, change or remove. The server decides; this only hides what it would refuse. */
export function manageableRoles(role: Role): Role[] {
  if (role === 'Owner') return ['Admin', 'Member', 'Viewer']
  if (role === 'Admin') return ['Member', 'Viewer']
  return []
}

/** The workspace around the current page, provided by WorkspaceLayout. */
export const useWorkspace = () => useOutletContext<Workspace>()

const all = ['workspaces']
const one = (id: string) => [...all, id]
const members = (id: string) => [...one(id), 'members']
const invitations = (id: string) => [...one(id), 'invitations']
const at = (workspaceId: string) => ({ params: { path: { workspaceId } } })

export const useWorkspaces = () => useQuery({ queryKey: all, queryFn: () => send(api.GET('/api/workspaces')) })

export const useWorkspaceDetails = (id: string) =>
  useQuery({ queryKey: one(id), queryFn: () => send(api.GET('/api/workspaces/{workspaceId}', at(id))) })

export const useMembers = (id: string) =>
  useQuery({ queryKey: members(id), queryFn: () => send(api.GET('/api/workspaces/{workspaceId}/members', at(id))) })

export const useInvitations = (id: string) =>
  useQuery({ queryKey: invitations(id), queryFn: () => send(api.GET('/api/workspaces/{workspaceId}/invitations', at(id))) })

/** A change that reloads `affected` afterwards, also when it fails, because a failure can mean the page is out of date. */
function useChange<Input, Output>(change: (input: Input) => Promise<Output>, affected: QueryKey, exact = false) {
  const queries = useQueryClient()
  return useMutation({
    mutationFn: change,
    onSettled: async () => {
      // A first load still under way would be reused as the reload, and it may predate the change.
      await queries.cancelQueries({ queryKey: affected, exact })
      await queries.invalidateQueries({ queryKey: affected, exact })
    },
  })
}

export const useCreateWorkspace = () =>
  useChange((name: string) => send(api.POST('/api/workspaces', { body: { name } })), all, true)

export const useRenameWorkspace = (id: string) =>
  useChange((name: string) => send(api.PATCH('/api/workspaces/{workspaceId}', { ...at(id), body: { name } })), all)

// Reloads only the list: the workspace itself is gone, or closed to someone who left.
export const useDeleteWorkspace = (id: string) =>
  useChange(() => send(api.DELETE('/api/workspaces/{workspaceId}', at(id))), all, true)

export const useLeaveWorkspace = (id: string) =>
  useChange((userId: string) => send(removal(id, userId)), all, true)

export const useRemoveMember = (id: string) =>
  useChange((userId: string) => send(removal(id, userId)), one(id))

export const useChangeRole = (id: string) =>
  useChange(
    ({ userId, role }: { userId: string; role: Role }) =>
      send(
        api.PUT('/api/workspaces/{workspaceId}/members/{userId}/role', {
          params: { path: { workspaceId: id, userId } },
          body: { role },
        }),
      ),
    one(id),
  )

export const useCreateInvitation = (id: string) =>
  useChange(
    (role: Role) => send(api.POST('/api/workspaces/{workspaceId}/invitations', { ...at(id), body: { role } })),
    invitations(id),
  )

export const useRevokeInvitation = (id: string) =>
  useChange(
    (invitationId: string) =>
      send(
        api.DELETE('/api/workspaces/{workspaceId}/invitations/{invitationId}', {
          params: { path: { workspaceId: id, invitationId } },
        }),
      ),
    invitations(id),
  )

/** What a link leads to. Asked again after sign-in, because the answer depends on who is asking. */
export const useInvitationPreview = (token: string, userId?: string) =>
  useQuery({
    queryKey: ['invitation', token, userId],
    queryFn: () => send(api.POST('/api/invitations/preview', { body: { token } })),
  })

export const useAcceptInvitation = () =>
  useChange((token: string) => send(api.POST('/api/invitations/accept', { body: { token } })), all, true)

function removal(workspaceId: string, userId: string) {
  return api.DELETE('/api/workspaces/{workspaceId}/members/{userId}', { params: { path: { workspaceId, userId } } })
}

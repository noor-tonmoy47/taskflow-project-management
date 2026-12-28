import { useQuery } from '@tanstack/react-query'
import { useOutletContext } from 'react-router'
import { api } from '../api/client'
import { send } from '../api/request'
import type { components } from '../api/schema'
import { useChange } from '../api/useChange'
import { useMembers, type Workspace } from '../workspaces/useWorkspaces'

export type Board = components['schemas']['Board']
export type BoardColumn = components['schemas']['BoardColumn']
export type TaskCard = components['schemas']['TaskCard']
export type TaskDetails = components['schemas']['TaskDetails']
export type TaskForm = components['schemas']['TaskForm']

/** The project around the current page, provided by ProjectLayout. */
export const useProject = () => useOutletContext<{ workspace: Workspace; board: Board }>()

const all = (workspaceId: string) => ['workspaces', workspaceId, 'projects']
const one = (workspaceId: string, projectId: string) => [...all(workspaceId), projectId]
const at = (workspaceId: string, projectId: string) => ({ params: { path: { workspaceId, projectId } } })

export const useProjects = (workspaceId: string) =>
  useQuery({
    queryKey: all(workspaceId),
    queryFn: () => send(api.GET('/api/workspaces/{workspaceId}/projects', { params: { path: { workspaceId } } })),
  })

export const useBoard = (workspaceId: string, projectId: string) =>
  useQuery({
    queryKey: one(workspaceId, projectId),
    queryFn: () => send(api.GET('/api/workspaces/{workspaceId}/projects/{projectId}', at(workspaceId, projectId))),
  })

export const useTask = (workspaceId: string, projectId: string, taskId: string) =>
  useQuery({
    queryKey: [...one(workspaceId, projectId), 'tasks', taskId],
    queryFn: () =>
      send(
        api.GET('/api/workspaces/{workspaceId}/projects/{projectId}/tasks/{taskId}', {
          params: { path: { workspaceId, projectId, taskId } },
        }),
      ),
    // An edit must start from the current version, not from one remembered from an earlier visit.
    gcTime: 0,
  })

/** Gives the name of an assignee, or nothing while the members are loading. */
export function useAssigneeName(workspaceId: string) {
  const { data: members } = useMembers(workspaceId)
  return (userId: string | null) =>
    userId && members ? (members.find((member) => member.userId === userId)?.displayName ?? 'Former member') : undefined
}

export const useCreateProject = (workspaceId: string) =>
  useChange(
    (name: string) =>
      send(api.POST('/api/workspaces/{workspaceId}/projects', { params: { path: { workspaceId } }, body: { name } })),
    all(workspaceId),
    true,
  )

export const useRenameProject = (workspaceId: string, projectId: string) =>
  useChange(
    (name: string) =>
      send(api.PATCH('/api/workspaces/{workspaceId}/projects/{projectId}', { ...at(workspaceId, projectId), body: { name } })),
    all(workspaceId),
  )

export const useArchiveProject = (workspaceId: string, projectId: string) =>
  useChange(
    () => send(api.POST('/api/workspaces/{workspaceId}/projects/{projectId}/archive', at(workspaceId, projectId))),
    all(workspaceId),
  )

export const useRestoreProject = (workspaceId: string, projectId: string) =>
  useChange(
    () => send(api.POST('/api/workspaces/{workspaceId}/projects/{projectId}/restore', at(workspaceId, projectId))),
    all(workspaceId),
  )

export const useAddColumn = (workspaceId: string, projectId: string) =>
  useChange(
    (name: string) =>
      send(
        api.POST('/api/workspaces/{workspaceId}/projects/{projectId}/columns', { ...at(workspaceId, projectId), body: { name } }),
      ),
    one(workspaceId, projectId),
    true,
  )

const atColumn = (workspaceId: string, projectId: string, columnId: string) => ({
  params: { path: { workspaceId, projectId, columnId } },
})

export const useRenameColumn = (workspaceId: string, projectId: string, columnId: string) =>
  useChange(
    (name: string) =>
      send(
        api.PATCH('/api/workspaces/{workspaceId}/projects/{projectId}/columns/{columnId}', {
          ...atColumn(workspaceId, projectId, columnId),
          body: { name },
        }),
      ),
    one(workspaceId, projectId),
    true,
  )

/** Puts a column after another one, or first when given null. */
export const useMoveColumn = (workspaceId: string, projectId: string, columnId: string) =>
  useChange(
    (afterColumnId: string | null) =>
      send(
        api.PUT('/api/workspaces/{workspaceId}/projects/{projectId}/columns/{columnId}/position', {
          ...atColumn(workspaceId, projectId, columnId),
          body: { afterColumnId },
        }),
      ),
    one(workspaceId, projectId),
    true,
  )

export const useDeleteColumn = (workspaceId: string, projectId: string, columnId: string) =>
  useChange(
    () =>
      send(
        api.DELETE('/api/workspaces/{workspaceId}/projects/{projectId}/columns/{columnId}', atColumn(workspaceId, projectId, columnId)),
      ),
    one(workspaceId, projectId),
    true,
  )

export const useCreateTask = (workspaceId: string, projectId: string, columnId: string) =>
  useChange(
    (title: string) =>
      send(
        api.POST('/api/workspaces/{workspaceId}/projects/{projectId}/tasks', {
          ...at(workspaceId, projectId),
          body: { columnId, title },
        }),
      ),
    one(workspaceId, projectId),
    true,
  )

// Editing and deleting reload only the board. Reloading the task as well would compare it with its own new version.
export const useEditTask = (workspaceId: string, projectId: string, taskId: string) =>
  useChange(
    (body: TaskForm) =>
      send(
        api.PUT('/api/workspaces/{workspaceId}/projects/{projectId}/tasks/{taskId}', {
          params: { path: { workspaceId, projectId, taskId } },
          body,
        }),
      ),
    one(workspaceId, projectId),
    true,
  )

export const useDeleteTask = (workspaceId: string, projectId: string, taskId: string) =>
  useChange(
    () =>
      send(
        api.DELETE('/api/workspaces/{workspaceId}/projects/{projectId}/tasks/{taskId}', {
          params: { path: { workspaceId, projectId, taskId } },
        }),
      ),
    one(workspaceId, projectId),
    true,
  )

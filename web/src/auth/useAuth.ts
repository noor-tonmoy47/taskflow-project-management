import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, forgetAntiforgeryToken, type User } from '../api/client'
import { ApiError, send } from '../api/request'

export const currentUserKey = ['current-user']

/** The signed-in user, or null when nobody is signed in. */
export function useCurrentUser() {
  return useQuery({
    queryKey: currentUserKey,
    queryFn: () =>
      send<User | null>(api.GET('/api/auth/me')).catch((error: unknown) => {
        if (error instanceof ApiError && error.status === 401) return null
        throw error
      }),
  })
}

export function useSubmitCredentials(action: 'sign-in' | 'register') {
  const queries = useQueryClient()
  return useMutation({
    mutationFn: ({ displayName = '', email = '', password = '' }: Record<string, string>) =>
      send(
        action === 'register'
          ? api.POST('/api/auth/register', { body: { displayName, email, password } })
          : api.POST('/api/auth/sign-in', { body: { email, password } }),
      ),
    onSuccess: (user) => {
      forgetAntiforgeryToken()
      queries.setQueryData(currentUserKey, user)
    },
  })
}

export function useSignOut() {
  const queries = useQueryClient()
  return useMutation({
    mutationFn: () => send(api.POST('/api/auth/sign-out')),
    onSuccess: () => {
      forgetAntiforgeryToken()
      queries.setQueryData(currentUserKey, null)
      queries.removeQueries({ predicate: (query) => query.queryKey[0] !== currentUserKey[0] })
    },
  })
}

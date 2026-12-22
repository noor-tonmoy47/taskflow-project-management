import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, forgetAntiforgeryToken, type User } from '../api/client'

const currentUser = ['current-user']

export type FieldErrors = { email?: string; password?: string }

/** A refused sign-in or registration, worded for the person filling in the form. */
export class AuthError extends Error {
  readonly fields: FieldErrors

  constructor(message: string, fields: FieldErrors = {}) {
    super(message)
    this.fields = fields
  }
}

/** The signed-in user, or null when nobody is signed in. */
export function useCurrentUser() {
  return useQuery({
    queryKey: currentUser,
    queryFn: async (): Promise<User | null> => {
      const { data, response } = await api.GET('/api/auth/me')
      if (data) return data
      if (response.status === 401) return null
      throw new Error(`Unexpected status ${response.status}`)
    },
  })
}

export function useSubmitCredentials(action: 'sign-in' | 'register') {
  const queries = useQueryClient()
  return useMutation({
    mutationFn: async (body: { email: string; password: string }): Promise<User> => {
      const { data, error, response } = await api.POST(`/api/auth/${action}`, { body })
      if (data) return data
      if (response.status === 429) throw new AuthError('Too many attempts. Wait a minute, then try again.')
      const problem = error as { detail?: string; errors?: Record<string, string[]> } | undefined
      if (problem?.errors) {
        throw new AuthError('', { email: problem.errors.email?.[0], password: problem.errors.password?.[0] })
      }
      throw new AuthError(problem?.detail ?? 'TaskFlow could not complete this. Try again in a moment.')
    },
    onSuccess: (user) => {
      forgetAntiforgeryToken()
      queries.setQueryData(currentUser, user)
    },
  })
}

export function useSignOut() {
  const queries = useQueryClient()
  return useMutation({
    mutationFn: async () => {
      const { response } = await api.POST('/api/auth/sign-out')
      if (!response.ok) throw new Error(`Unexpected status ${response.status}`)
    },
    onSuccess: () => {
      forgetAntiforgeryToken()
      queries.removeQueries({ predicate: (query) => query.queryKey[0] !== currentUser[0] })
      queries.setQueryData(currentUser, null)
    },
  })
}

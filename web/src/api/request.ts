/** A failed request, worded for the person using the app. */
export class ApiError extends Error {
  /** 0 when the server could not be reached. */
  readonly status: number
  /** Messages to show at a form field, by field name. */
  readonly fields: Record<string, string>

  constructor(message: string, status: number, fields: Record<string, string> = {}) {
    super(message)
    this.status = status
    this.fields = fields
  }
}

const messages: Record<number, string> = {
  401: 'You are signed out. Sign in to continue.',
  403: 'Your role does not allow this.',
  404: 'This is no longer available.',
  429: 'Too many attempts. Wait a minute, then try again.',
}

interface Problem {
  detail?: string | null
  errors?: Record<string, string[]>
}

/** Unwraps an API call: gives its data, or throws an ApiError. */
export async function send<T>(call: Promise<{ data?: T; error?: unknown; response: Response }>): Promise<T> {
  let result
  try {
    result = await call
  } catch {
    throw new ApiError('TaskFlow could not be reached. Check your connection and try again.', 0)
  }
  const { data, error, response } = result
  if (response.ok) return data as T

  const problem = error as Problem | undefined
  const fields = Object.fromEntries(Object.entries(problem?.errors ?? {}).map(([name, [first]]) => [name, first ?? '']))
  const message = problem?.errors
    ? 'Check the highlighted fields.'
    : (problem?.detail ?? messages[response.status] ?? 'TaskFlow could not complete this. Try again in a moment.')
  throw new ApiError(message, response.status, fields)
}

import { notifyManager, QueryCache, QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { useState, type ReactNode } from 'react'
import { ApiError } from './api/request'
import { currentUserKey } from './auth/useAuth'

// Show changes before the next frame. By default they come one frame later, and a dropped card flashes in its old place.
notifyManager.setScheduler(queueMicrotask)

function createClient() {
  const client: QueryClient = new QueryClient({
    defaultOptions: { queries: { retry: false } },
    queryCache: new QueryCache({
      // The session ended while the app was open: show the sign-in page.
      onError: (error) => {
        if (error instanceof ApiError && error.status === 401) client.setQueryData(currentUserKey, null)
      },
    }),
  })
  return client
}

export function Providers({ children }: { children: ReactNode }) {
  const [client] = useState(createClient)
  return <QueryClientProvider client={client}>{children}</QueryClientProvider>
}

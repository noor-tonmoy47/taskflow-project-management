import { Navigate, Route, Routes } from 'react-router'
import { AuthPage } from './auth/AuthPage'
import { useCurrentUser } from './auth/useAuth'
import { HomePage } from './HomePage'

export function App() {
  const { data: user, isPending, isError, refetch } = useCurrentUser()

  if (isPending) return null
  if (isError) {
    return (
      <main className="outage">
        <h1>TaskFlow can’t be reached</h1>
        <p>Check your connection. If it is working, the server may be restarting.</p>
        <button type="button" className="button" onClick={() => void refetch()}>Try again</button>
      </main>
    )
  }

  // Distinct keys give each form its own state, so an error on one does not appear on the other.
  return user ? (
    <Routes>
      <Route path="/" element={<HomePage user={user} />} />
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  ) : (
    <Routes>
      <Route path="/sign-in" element={<AuthPage key="sign-in" action="sign-in" />} />
      <Route path="/register" element={<AuthPage key="register" action="register" />} />
      <Route path="*" element={<Navigate to="/sign-in" replace />} />
    </Routes>
  )
}

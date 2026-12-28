import { Navigate, Route, Routes, useLocation } from 'react-router'
import { AuthPage } from './auth/AuthPage'
import { useCurrentUser } from './auth/useAuth'
import { BoardPage } from './projects/BoardPage'
import { ProjectLayout } from './projects/ProjectLayout'
import { ProjectSettingsPage } from './projects/ProjectSettingsPage'
import { ProjectsPage } from './projects/ProjectsPage'
import { TaskPage } from './projects/TaskPage'
import { Shell } from './Shell'
import { HomePage } from './workspaces/HomePage'
import { InvitePage } from './workspaces/InvitePage'
import { MembersPage } from './workspaces/MembersPage'
import { SettingsPage } from './workspaces/SettingsPage'
import { WorkspaceLayout } from './workspaces/WorkspaceLayout'

export function App() {
  const { data: user, isPending, isError, refetch } = useCurrentUser()
  const location = useLocation()

  if (isPending) return null
  if (isError) {
    return (
      <main className="page">
        <h1>TaskFlow can’t be reached</h1>
        <p>Check your connection. If it is working, the server may be restarting.</p>
        <button type="button" className="button" onClick={() => void refetch()}>Try again</button>
      </main>
    )
  }

  if (!user) {
    // Distinct keys give each form its own state, so an error on one does not appear on the other.
    return (
      <Routes>
        <Route path="/sign-in" element={<AuthPage key="sign-in" action="sign-in" />} />
        <Route path="/register" element={<AuthPage key="register" action="register" />} />
        <Route path="/invite" element={<InvitePage user={null} />} />
        <Route path="*" element={<Navigate to="/sign-in" replace state={{ next: location.pathname }} />} />
      </Routes>
    )
  }

  const next = (location.state as { next?: string } | null)?.next ?? '/'
  return (
    <Routes>
      <Route path="/sign-in" element={<Navigate to={next} replace />} />
      <Route path="/register" element={<Navigate to={next} replace />} />
      <Route path="/invite" element={<InvitePage user={user} />} />
      <Route element={<Shell user={user} />}>
        <Route path="/" element={<HomePage />} />
        <Route path="/workspaces/:id" element={<WorkspaceLayout />}>
          <Route index element={<ProjectsPage />} />
          <Route path="projects/:projectId" element={<ProjectLayout />}>
            <Route index element={<BoardPage />} />
            <Route path="settings" element={<ProjectSettingsPage />} />
            <Route path="tasks/:taskId" element={<TaskPage />} />
          </Route>
          <Route path="members" element={<MembersPage />} />
          <Route path="settings" element={<SettingsPage />} />
        </Route>
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}

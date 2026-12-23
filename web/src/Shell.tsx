import { Link, Outlet } from 'react-router'
import type { User } from './api/client'
import { useSignOut } from './auth/useAuth'
import { ErrorMessage } from './Field'
import { Logo } from './Logo'

/** The frame around every signed-in page. */
export function Shell({ user }: { user: User }) {
  const signOut = useSignOut()
  return (
    <>
      <header className="bar">
        <Link to="/" className="bar-home" aria-label="TaskFlow, your workspaces"><Logo /></Link>
        <span className="bar-user">{user.displayName}</span>
        <button type="button" className="button button-quiet" disabled={signOut.isPending} onClick={() => signOut.mutate()}>
          Sign out
        </button>
      </header>
      <main className="page">
        <ErrorMessage error={signOut.error} />
        <Outlet context={user} />
      </main>
    </>
  )
}

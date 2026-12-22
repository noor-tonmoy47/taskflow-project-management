import type { User } from './api/client'
import { useSignOut } from './auth/useAuth'
import { Logo } from './Logo'
import { RoadmapBoard } from './RoadmapBoard'

export function HomePage({ user }: { user: User }) {
  const signOut = useSignOut()
  return (
    <div className="home">
      <header className="bar">
        <Logo />
        <span className="bar-user">{user.email}</span>
        <button type="button" className="button button-quiet" disabled={signOut.isPending} onClick={() => signOut.mutate()}>
          Sign out
        </button>
      </header>
      <main>
        {signOut.isError && <p role="alert" className="form-error">You are still signed in. Try signing out again.</p>}
        <h1>You’re in. Workspaces come next.</h1>
        <p className="lede">Creating workspaces and boards isn’t available yet. This is what is planned, in order.</p>
        <RoadmapBoard />
      </main>
    </div>
  )
}

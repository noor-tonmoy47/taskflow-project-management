import { Link, useLocation } from 'react-router'
import { ErrorMessage, Field, Form } from '../Field'
import { Logo } from '../Logo'
import { RoadmapBoard } from '../RoadmapBoard'
import { usePageTitle } from '../usePageTitle'
import { useSubmitCredentials } from './useAuth'

const copy = {
  'sign-in': {
    title: 'Sign in',
    button: 'Sign in',
    other: { question: 'New to TaskFlow?', link: 'Create an account', to: '/register' },
  },
  register: {
    title: 'Create your account',
    button: 'Create account',
    other: { question: 'Already have an account?', link: 'Sign in', to: '/sign-in' },
  },
}

export function AuthPage({ action }: { action: 'sign-in' | 'register' }) {
  const { title, button, other } = copy[action]
  const submit = useSubmitCredentials(action)
  const { state } = useLocation() // Where to go afterwards, kept when switching between the two forms.
  const registering = action === 'register'
  usePageTitle(title)

  return (
    <div className="auth">
      <main className="auth-panel">
        <Logo />
        <Form onSubmit={submit.mutate} error={submit.error} className="stack">
          <h1>{title}</h1>
          <ErrorMessage error={submit.error} />
          {registering && (
            <Field name="displayName" label="Name" autoComplete="name" hint="Shown to people you work with." error={submit.error} />
          )}
          <Field name="email" label="Email" type="email" autoComplete="username" error={submit.error} />
          <Field
            name="password"
            label="Password"
            type="password"
            autoComplete={registering ? 'new-password' : 'current-password'}
            hint={registering ? 'At least 12 characters. A short phrase works well.' : undefined}
            error={submit.error}
          />
          <button type="submit" className="button" disabled={submit.isPending}>{button}</button>
        </Form>
        <p>{other.question} <Link to={other.to} state={state}>{other.link}</Link></p>
      </main>
      <aside className="auth-board" aria-labelledby="pitch">
        <h2 id="pitch">Work moves across the board, and everyone sees it move.</h2>
        <RoadmapBoard />
      </aside>
    </div>
  )
}

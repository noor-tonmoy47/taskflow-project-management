import { useEffect, useRef, type FormEvent } from 'react'
import { Link } from 'react-router'
import { Logo } from '../Logo'
import { RoadmapBoard } from '../RoadmapBoard'
import { AuthError, useSubmitCredentials } from './useAuth'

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
  const form = useRef<HTMLFormElement>(null)

  const refused = submit.error instanceof AuthError ? submit.error : null
  const fields = refused?.fields ?? {}
  const message = submit.error && (refused ? refused.message : 'TaskFlow could not be reached. Check your connection and try again.')

  useEffect(() => {
    form.current?.querySelector<HTMLInputElement>('[aria-invalid="true"]')?.focus()
  }, [submit.error])

  function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const data = new FormData(event.currentTarget)
    submit.mutate({ email: String(data.get('email')), password: String(data.get('password')) })
  }

  return (
    <div className="auth">
      <main className="auth-panel">
        <Logo />
        <form ref={form} onSubmit={onSubmit} noValidate>
          <h1>{title}</h1>
          {message && <p role="alert" className="form-error">{message}</p>}
          <Field name="email" label="Email" type="email" autoComplete="username" error={fields.email} />
          <Field
            name="password"
            label="Password"
            type="password"
            autoComplete={action === 'register' ? 'new-password' : 'current-password'}
            hint={action === 'register' ? 'At least 12 characters. A short phrase works well.' : undefined}
            error={fields.password}
          />
          <button type="submit" className="button" disabled={submit.isPending}>{button}</button>
        </form>
        <p>{other.question} <Link to={other.to}>{other.link}</Link></p>
      </main>
      <aside className="auth-board" aria-labelledby="pitch">
        <h2 id="pitch">Work moves across the board, and everyone sees it move.</h2>
        <RoadmapBoard />
      </aside>
    </div>
  )
}

interface FieldProps {
  name: string
  label: string
  type: string
  autoComplete: string
  hint?: string
  error?: string
}

function Field({ name, label, type, autoComplete, hint, error }: FieldProps) {
  const note = error ?? hint
  return (
    <div className="field">
      <label htmlFor={name}>{label}</label>
      <input
        id={name}
        name={name}
        type={type}
        autoComplete={autoComplete}
        aria-invalid={error ? true : undefined}
        aria-describedby={note ? `${name}-note` : undefined}
      />
      {note && <p id={`${name}-note`} className={error ? 'note note-error' : 'note'}>{note}</p>}
    </div>
  )
}

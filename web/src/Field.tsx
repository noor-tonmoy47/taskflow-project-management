import { useEffect, useRef, type FormEvent, type InputHTMLAttributes, type ReactNode } from 'react'
import { ApiError } from './api/request'

interface FieldProps extends InputHTMLAttributes<HTMLInputElement> {
  name: string
  label: string
  hint?: string
  /** The last failure of the form this field is in. */
  error?: Error | null
}

export function Field({ name, label, hint, error, ...input }: FieldProps) {
  const problem = error instanceof ApiError ? error.fields[name] : undefined
  const note = problem ?? hint
  return (
    <div className="field">
      <label htmlFor={name}>{label}</label>
      <input
        id={name}
        name={name}
        aria-invalid={problem ? true : undefined}
        aria-describedby={note ? `${name}-note` : undefined}
        {...input}
      />
      {note && <p id={`${name}-note`} className={problem ? 'note note-error' : 'note'}>{note}</p>}
    </div>
  )
}

/** Shows a failure, unless its fields already explain it. */
export function ErrorMessage({ error }: { error?: Error | null }) {
  if (!error || (error instanceof ApiError && Object.keys(error.fields).length > 0)) return null
  return <p role="alert" className="form-error">{error.message}</p>
}

interface FormProps {
  onSubmit: (values: Record<string, string>) => void
  error?: Error | null
  className?: string
  children: ReactNode
}

/** A form checked by the server, which moves focus to the first field that was refused. */
export function Form({ onSubmit, error, className, children }: FormProps) {
  const form = useRef<HTMLFormElement>(null)

  useEffect(() => {
    if (error) form.current?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus()
  }, [error])

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const entries = [...new FormData(event.currentTarget)].map(([name, value]) => [name, String(value)])
    onSubmit(Object.fromEntries(entries) as Record<string, string>)
  }

  return <form ref={form} className={className} onSubmit={submit} noValidate>{children}</form>
}

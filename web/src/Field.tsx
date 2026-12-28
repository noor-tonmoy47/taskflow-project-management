import {
  useEffect,
  useId,
  useRef,
  type FormEvent,
  type InputHTMLAttributes,
  type ReactNode,
  type SelectHTMLAttributes,
  type TextareaHTMLAttributes,
} from 'react'
import { ApiError } from './api/request'

interface FieldOptions {
  name: string
  label: string
  hint?: string
  /** The last failure of the form this field is in. */
  error?: Error | null
}

/** A label, a control and a note, which is the hint or the reason the value was refused. */
function useField({ name, label, hint, error }: FieldOptions) {
  const id = useId()
  const problem = error instanceof ApiError ? error.fields[name] : undefined
  const note = problem ?? hint
  return {
    control: {
      id,
      name,
      'aria-invalid': problem ? true : undefined,
      'aria-describedby': note ? `${id}-note` : undefined,
    },
    frame: (control: ReactNode) => (
      <div className="field">
        <label htmlFor={id}>{label}</label>
        {control}
        {note && <p id={`${id}-note`} className={problem ? 'note note-error' : 'note'}>{note}</p>}
      </div>
    ),
  }
}

export function Field({ name, label, hint, error, ...input }: FieldOptions & InputHTMLAttributes<HTMLInputElement>) {
  const { control, frame } = useField({ name, label, hint, error })
  return frame(<input {...control} {...input} />)
}

export function TextAreaField({ name, label, hint, error, ...area }: FieldOptions & TextareaHTMLAttributes<HTMLTextAreaElement>) {
  const { control, frame } = useField({ name, label, hint, error })
  return frame(<textarea {...control} {...area} />)
}

export function SelectField({ name, label, hint, error, ...select }: FieldOptions & SelectHTMLAttributes<HTMLSelectElement>) {
  const { control, frame } = useField({ name, label, hint, error })
  return frame(<select {...control} {...select} />)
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

import { useState } from 'react'

interface ConfirmButtonProps {
  label: string
  /** Read out in place of the label, when the label alone is ambiguous in a list. */
  name?: string
  question: string
  confirm: string
  disabled?: boolean
  onConfirm: () => void
}

/** A button for something hard to undo: the first press asks, the second acts. */
export function ConfirmButton({ label, name, question, confirm, disabled, onConfirm }: ConfirmButtonProps) {
  const [asking, setAsking] = useState(false)
  if (!asking) {
    return (
      <button type="button" className="button button-quiet" aria-label={name} disabled={disabled} onClick={() => setAsking(true)}>
        {label}
      </button>
    )
  }
  return (
    <span className="confirm" role="group" aria-label={question}>
      <span>{question}</span>
      <button
        type="button"
        className="button button-danger"
        autoFocus
        onClick={() => {
          setAsking(false)
          onConfirm()
        }}
      >
        {confirm}
      </button>
      <button type="button" className="button button-quiet" onClick={() => setAsking(false)}>Cancel</button>
    </span>
  )
}

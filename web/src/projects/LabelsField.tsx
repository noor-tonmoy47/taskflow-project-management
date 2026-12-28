import { useState } from 'react'
import { Field } from '../Field'
import { useProject } from './useProjects'

export const splitLabels = (text: string) => text.split(',').map((label) => label.trim()).filter(Boolean)

/** Labels typed as text, with those already used on the board one press away. */
export function LabelsField({ labels, error }: { labels: string[]; error?: Error | null }) {
  const { board } = useProject()
  const [text, setText] = useState(labels.join(', '))
  const typed = splitLabels(text)
  const isTyped = (label: string) => typed.some((other) => other.toLowerCase() === label.toLowerCase())
  const onBoard = board.columns.flatMap((column) => column.tasks.flatMap((task) => task.labels))
  const suggestions = [...new Set(onBoard)].filter((label) => !isTyped(label)).sort()

  return (
    <>
      <Field
        name="labels"
        label="Labels"
        hint="Separate labels with commas."
        autoComplete="off"
        value={text}
        onChange={(event) => setText(event.target.value)}
        error={error}
      />
      {suggestions.length > 0 && (
        <div className="actions" role="group" aria-label="Labels on this board">
          {suggestions.map((label) => (
            <button
              key={label}
              type="button"
              className="button button-quiet"
              aria-label={`Add label ${label}`}
              onClick={() => setText([...typed, label].join(', '))}
            >
              {label}
            </button>
          ))}
        </div>
      )}
    </>
  )
}

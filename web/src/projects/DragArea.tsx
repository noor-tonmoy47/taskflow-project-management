import {
  DndContext,
  DragOverlay,
  MouseSensor,
  pointerWithin,
  TouchSensor,
  useSensor,
  useSensors,
  type CollisionDetection,
  type DragEndEvent,
} from '@dnd-kit/core'
import { useState, type ReactNode } from 'react'
import { findTask, placeOf, type Move, type Place } from './board'
import type { BoardColumn, TaskCard } from './useProjects'

// A click still opens a card, a swipe still scrolls, and a short hold picks a card up on a touch screen.
const mouse = { activationConstraint: { distance: 5 } }
const touch = { activationConstraint: { delay: 200, tolerance: 5 } }

// The library's own messages read out IDs. The form on the task page is the way to move a task without seeing the board.
const silent = () => undefined
const accessibility = {
  announcements: { onDragStart: silent, onDragOver: silent, onDragEnd: silent, onDragCancel: silent },
  screenReaderInstructions: { draggable: '' },
}

/** Finds the card that the held one would come after: the lowest one above the pointer. Without one, it finds the column. */
const findPlace: CollisionDetection = (args) => {
  const { active, droppableContainers, droppableRects, pointerCoordinates } = args
  const place = (container: (typeof droppableContainers)[number]) => container.data.current as Place
  const [column] = pointerWithin({ ...args, droppableContainers: droppableContainers.filter((c) => !place(c).afterTaskId) })
  if (!column || !pointerCoordinates) return []

  let found = { id: column.id, middle: -Infinity }
  for (const container of droppableContainers) {
    const rect = droppableRects.get(container.id)
    const { columnId, afterTaskId } = place(container)
    if (!rect || !afterTaskId || columnId !== column.id || container.id === active.id) continue
    const middle = rect.top + rect.height / 2
    if (middle < pointerCoordinates.y && middle > found.middle) found = { id: container.id, middle }
  }
  return [{ id: found.id }]
}

interface DragAreaProps {
  /** The columns as shown, so without the tasks that a filter hides. */
  columns: BoardColumn[]
  onMove: (move: Move) => void
  /** Draws the card that follows the pointer. */
  heldCard: (task: TaskCard) => ReactNode
  children: ReactNode
}

/** Lets people drag the cards inside it. Every place to drop has a `Place` as its data. */
export function DragArea({ columns, onMove, heldCard, children }: DragAreaProps) {
  const sensors = useSensors(useSensor(MouseSensor, mouse), useSensor(TouchSensor, touch))
  const [heldId, setHeldId] = useState('')
  const held = findTask(columns, heldId)

  function drop({ active, over }: DragEndEvent) {
    setHeldId('')
    const taskId = String(active.id)
    const from = placeOf(columns, taskId)
    const to = over?.data.current as Place | undefined
    if (!from || !to || (from.columnId === to.columnId && from.afterTaskId === to.afterTaskId)) return
    onMove({ taskId, ...to })
  }

  return (
    <DndContext
      accessibility={accessibility}
      collisionDetection={findPlace}
      sensors={sensors}
      onDragStart={({ active }) => setHeldId(String(active.id))}
      onDragCancel={() => setHeldId('')}
      onDragEnd={drop}
    >
      {children}
      <DragOverlay dropAnimation={null}>{held && heldCard(held)}</DragOverlay>
    </DndContext>
  )
}

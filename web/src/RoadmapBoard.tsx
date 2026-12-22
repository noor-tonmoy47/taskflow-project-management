/** TaskFlow's own plan, kept in step with docs/progress.md. Shown until real boards exist. */
const columns = [
  {
    name: 'To do',
    cards: ['Workspaces and invitations', 'Kanban boards', 'Live updates', 'Comments and activity'],
  },
  { name: 'In progress', cards: [] },
  { name: 'Done', cards: ['Accounts and sign-in'] },
]

export function RoadmapBoard() {
  return (
    <div className="board">
      {columns.map(({ name, cards }) => (
        <section key={name} className="column" aria-label={name}>
          <h3>{name}</h3>
          <ul>
            {cards.map((card) => (
              <li key={card} className={name === 'Done' ? 'card card-moved' : 'card'}>{card}</li>
            ))}
          </ul>
        </section>
      ))}
    </div>
  )
}

/** TaskFlow's own plan, kept in step with docs/progress.md. The newest finished item is highlighted. */
const newest = 'Kanban boards'
const columns = [
  { name: 'To do', cards: ['Live updates', 'Comments and activity'] },
  { name: 'In progress', cards: [] },
  { name: 'Done', cards: [newest, 'Workspaces and invitations', 'Accounts and sign-in'] },
]

export function RoadmapBoard() {
  return (
    <div className="board">
      {columns.map(({ name, cards }) => (
        <section key={name} className="column" aria-label={name}>
          <h3>{name}</h3>
          <ul>
            {cards.map((card) => (
              <li key={card} className={card === newest ? 'card card-moved' : 'card'}>{card}</li>
            ))}
          </ul>
        </section>
      ))}
    </div>
  )
}

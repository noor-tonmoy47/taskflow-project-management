# 0009: Order columns and tasks with text keys

Status: Accepted, 2026-12-28

## Context

People arrange columns and tasks by hand, and the order must survive a reload. Several people may move things on the same board at once. In Increment 4 every changed row also becomes an event for other viewers, so a move should change as little as possible.

## Options

- **Whole numbers, 1, 2, 3:** easy to read, but moving a task to the top rewrites every row below it. Two moves at once then compete for the same rows.
- **Numbers with a gap, or halfway fractions:** a move changes one row, but after about 28 to 50 moves into the same gap there are no digits left, and the column must be renumbered.
- **Text keys that sort between their neighbours:** a move changes one row and there is always room, because a key can get longer. The keys mean nothing to a person reading the table.

## Decision

Store a text key per column and task, made by `PositionKey.Between`. It reads the two neighbours as fractions, digit by digit, and picks one in the middle. The database column uses the `C` collation, which sorts by character code, so PostgreSQL and the code agree on the order.

The function is about 20 lines and needs no library. A test inserts 5,000 items at random places and checks the order.

## Consequences

- A move writes one row.
- Two moves into the same gap at the same moment produce the same key. The ID then decides the order, so everyone still sees the same board.
- Keys grow by about one character for every five or six moves to the same end of a list. At this scale that does not matter. If it ever did, a column could be given fresh keys without changing the design.

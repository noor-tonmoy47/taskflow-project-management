# Decision records

Each record explains one significant choice: the situation, the options, the decision and what it costs. Accepted records are not rewritten. If a decision changes, a new record replaces the old one and both link to each other.

| # | Decision | Status |
|---|---|---|
| [0001](0001-dotnet-backend.md) | Build the backend in .NET 10 | Accepted |
| [0002](0002-modular-monolith.md) | Structure the system as a modular monolith | Accepted |
| [0003](0003-postgresql-schema-per-module.md) | Use one PostgreSQL database with a schema per module | Accepted |
| [0004](0004-cookie-authentication.md) | Authenticate with cookies | Accepted |
| [0005](0005-transactional-outbox.md) | Deliver events through a transactional outbox | Accepted |
| [0006](0006-signalr-live-updates.md) | Use SignalR for live updates | Accepted |
| [0007](0007-vps-docker-compose.md) | Host on one VPS with Docker Compose | Accepted |
| [0008](0008-single-use-invitation-links.md) | Invite people with single-use links | Accepted |
| [0009](0009-text-position-keys.md) | Order columns and tasks with text keys | Accepted |
| [0010](0010-drag-and-drop-library.md) | Drag tasks with dnd-kit | Accepted |

Records for RabbitMQ and Redis will be written in Increments 6 and 7, when they are introduced. Neither is needed to handle the load of 100 users. They are included to demonstrate reliable messaging and multi-instance operation, and the records will say so.

# TaskFlow

A real-time project management platform: workspaces, projects and Kanban boards that update live for everyone viewing them.

> **Status: design stage.** The documentation is in place and no application code exists yet. See [progress](docs/progress.md) for what is done and what is next.

TaskFlow is a portfolio project sized for about 100 users. It is a modular monolith, and its design choices, including the ones that go beyond what 100 users need, are explained in the [decision records](docs/decisions/README.md).

## Planned features

**v1.0**
- Accounts and sign-in
- Workspaces with Owner, Admin, Member and Viewer roles
- Projects with Kanban boards
- Live board updates
- Task comments and activity history
- A one-click demo that needs no account

**After v1.0**
- In-app and email notifications
- Presence: see who is viewing a board

## Technology

| Area | Choice | Arrives in |
|---|---|---|
| Backend | .NET 10, ASP.NET Core, EF Core | Increment 1 |
| Database | PostgreSQL | Increment 1 |
| Frontend | React, TypeScript, Vite | Increment 1 |
| Hosting | Docker Compose and Caddy on a VPS | Increment 1 |
| Real-time | SignalR over WebSockets | Increment 4 |
| Messaging | Transactional outbox, then RabbitMQ | Increments 4 and 6 |
| Presence and scale-out | Redis | Increment 7 |

## Documentation

| Document | Answers |
|---|---|
| [Requirements](docs/requirements.md) | What is being built, for whom, and how we know it works |
| [Progress](docs/progress.md) | What is done, in progress and next |
| [Architecture](docs/architecture.md) | How the system is structured and why it behaves as it does |
| [Decision records](docs/decisions/README.md) | Which options were considered and what each choice costs |

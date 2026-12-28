# TaskFlow

A real-time project management platform: workspaces, projects and Kanban boards that update live for everyone viewing them.

> **Status: Increment 3 of 7 is done.** Accounts, workspaces, projects and Kanban boards work. Live updates are next, and there is no public deployment yet. See [progress](docs/progress.md).

TaskFlow is a portfolio project sized for about 100 users. It is a modular monolith, and its design choices, including the ones that go beyond what 100 users need, are explained in the [decision records](docs/decisions/README.md).

## Features

**Available now**
- Accounts and sign-in
- Workspaces with Owner, Admin, Member and Viewer roles
- Invitation links that work once
- Projects with boards, columns and tasks
- Tasks that can be dragged across the board, or moved without dragging
- Board filters by title, assignee and label
- A warning when two people edit the same task, showing what the other changed

**Planned for v1.0**
- Live board updates
- Task comments and activity history
- A one-click demo that needs no account

**Planned after v1.0**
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

## Run it locally

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), [Node.js](https://nodejs.org) 22.13 or later, and Docker.

```sh
docker compose -f deploy/compose.yaml up -d --wait       # database
dotnet run --project src/TaskFlow.Api -- migrate         # create or update tables
dotnet run --project src/TaskFlow.Api                    # API on http://localhost:5080
```

In a second terminal:

```sh
cd web
npm ci
npm run dev
```

Open <http://localhost:5173>.

## Run the checks

| Command | Checks |
|---|---|
| `dotnet test` | API against a real PostgreSQL, role rules and module boundaries. Needs Docker running. |
| `npm run lint`, `npm test`, `npm run build` in `web/` | Web app |
| `npx playwright install chromium`, then `npm run e2e` in `web/` | Main flows in a browser. Needs the local database; starts the API and web app itself. |

After changing an API endpoint, run `dotnet build` and then `npm run api-types` in `web/` to update the web app's types.

## Documentation

| Document | Answers |
|---|---|
| [Requirements](docs/requirements.md) | What is being built, for whom, and how we know it works |
| [Progress](docs/progress.md) | What is done, in progress and next |
| [Architecture](docs/architecture.md) | How the system is structured and why it behaves as it does |
| [Decision records](docs/decisions/README.md) | Which options were considered and what each choice costs |
| [Operations](docs/operations.md) | How to deploy, roll back, back up and restore |

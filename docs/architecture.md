# Architecture

This describes the target design. Parts not yet built are marked with the increment that introduces them; [progress.md](progress.md) shows current status. The reasons behind the main choices are in the [decision records](decisions/README.md).

## Overview

TaskFlow is a modular monolith: one API process and one PostgreSQL database, divided into modules with enforced boundaries. A separate worker process joins in Increment 6 to handle slow or retryable work such as email.

```mermaid
flowchart LR
    browser["Browser<br/>React app"]
    subgraph vps["VPS, Docker Compose"]
        caddy["Caddy<br/>HTTPS, static files"]
        api["TaskFlow.Api<br/>REST and SignalR"]
        db[("PostgreSQL")]
        mq["RabbitMQ<br/>Increment 6"]
        worker["TaskFlow.Worker<br/>Increment 6"]
        redis[("Redis<br/>Increment 7")]
    end
    email["Email provider<br/>Increment 6"]

    browser -->|HTTPS and WebSocket| caddy
    caddy --> api
    api --> db
    api -.-> mq
    mq -.-> worker
    worker -.-> db
    worker -.-> email
    api -.-> redis
```

Solid lines are the v1.0 system. Dotted lines come later.

## Modules

| Module | Owns | Schema | Increment |
|---|---|---|---|
| Identity | Accounts, sessions, demo users | `identity` | 1 |
| Workspaces | Workspaces, members, roles, invitations | `workspaces` | 2 |
| Projects | Projects, columns, tasks | `projects` | 3 |
| Collaboration | Comments, activity history | `collaboration` | 5 |
| Notifications | Alerts and preferences | `notifications` | 6 |

```mermaid
flowchart TD
    workspaces["Workspaces"] --> identityC["Identity.Contracts"]
    projects["Projects"] --> workspacesC["Workspaces.Contracts"]
    collaboration["Collaboration"] --> workspacesC
    collaboration --> projectsC["Projects.Contracts"]
    notifications["Notifications"] --> projectsC
    notifications --> collaborationC["Collaboration.Contracts"]
    notifications --> identityC
```

### Boundary rules

1. A module may reference another module only through its `Contracts` project, which holds interfaces, data types and events.
2. A module reads and writes only its own schema. There are no foreign keys between schemas; other modules' records are referenced by ID.
3. Modules use a direct contract call when they need an answer now, such as a permission check. They use events when something has already happened and others may react.
4. The API project wires modules together and contains no business rules.

Architecture tests enforce rule 1 from Increment 1.

## Data model

```mermaid
erDiagram
    USER ||--o{ MEMBERSHIP : has
    WORKSPACE ||--o{ MEMBERSHIP : has
    WORKSPACE ||--o{ INVITATION : issues
    WORKSPACE ||--o{ PROJECT : contains
    PROJECT ||--o{ COLUMN : has
    COLUMN ||--o{ TASK : holds
    TASK ||--o{ COMMENT : has
    TASK ||--o{ ACTIVITY : records
```

Relationships that cross a module, such as task to comment, are logical references and not database foreign keys.

- **Task and column order** is stored as a position key that sorts between its neighbours, so a move updates one row. If two moves produce the same key, the ID breaks the tie. See [decision 0009](decisions/0009-text-position-keys.md).
- **Labels** are stored on the task as a list of words. There is no table of labels, so renaming one means editing each task.
- **Assignees** are stored as user IDs. Someone who leaves the workspace keeps their tasks and is shown as a former member.
- **One Owner per workspace** is guaranteed by a unique index as well as by the code.
- **Versions** on editable records detect conflicting edits.
- **Times** are stored in UTC. Due dates are calendar dates without a time.

## Key flows

### Checking a permission

Every endpoint under `/api/workspaces/{workspaceId}` declares the lowest role it accepts with `RequireWorkspaceRole`, from `Workspaces.Contracts`. The Projects module uses the same check, and looks up a possible assignee through `IWorkspaceAccess`.

1. The role is read from the database on every request, so removing someone takes effect on their next one.
2. Someone who is not a member gets 404, which does not reveal that the workspace exists. A member whose role is too low gets 403.
3. Managing people has one more rule, in `RolePolicy`: you can only act on, and grant, roles below your own.

If two people change the same member at once, the second change is refused with 409, because it was checked against a role that no longer applies.

### Changing a project

Every endpoint under `/projects/{projectId}` also calls `RequireProject`, after the role check. It answers 404 unless the project belongs to the workspace in the address, and 409 if the project is archived and the request would change it. Columns and tasks are then looked up only within that project, so an ID from elsewhere finds nothing.

A task carries a version number that every change raises. The web app sends the version its form started from:

1. If the task has changed since, the API answers 409 and saves nothing.
2. The web app fetches the current task, keeps what the person typed, and lists what the other person changed.
3. The person saves their version over it, or continues from the current one.

Names of projects and columns have no version: the last one saved wins. The database refuses to delete a column that has tasks, even if one is added at the same moment.

### Moving a task

Dragging a card and the Move form on the task page send the same request: the column, the task it goes after, and the version the move is based on.

1. The API finds the next task in that column, makes a [position key](decisions/0009-text-position-keys.md) between the two, and writes one row. It answers with the new version.
2. If the task has changed, or its new column or the task before it is gone, the API answers 409 and moves nothing.
3. The web app shows a dragged card in its new place at once. If the move fails, the card goes back, a message says why, and the board reloads.
4. Several moves in a row are sent one at a time, so each one starts from the version that the one before it produced. A move that is still being saved is lost if the page is closed.

Filters work in the browser on the board that is already loaded. They are kept in the page address, so they survive a reload and a visit to a task. A card dropped on a filtered board goes right after the card shown above it.

### Accepting an invitation

```mermaid
sequenceDiagram
    participant B as Browser
    participant API
    participant DB as PostgreSQL

    Note over B: Opens /invite#token
    B->>API: Preview, token in the body
    API-->>B: Workspace, role and inviter
    Note over B: Signs in or registers if needed
    B->>API: Accept
    API->>DB: Mark as used, only if still unused, and add the member in one transaction
    alt This request marked it
        API-->>B: Workspace
    else Already used, expired or revoked
        API-->>B: 404, no longer valid
    end
```

Someone who is already a member goes straight to the workspace, and the link stays unused. The reasons for this design are in [decision 0008](decisions/0008-single-use-invitation-links.md).

### Changing a task and updating other viewers

Introduced in Increment 4.

```mermaid
sequenceDiagram
    participant A as Browser A
    participant API
    participant DB as PostgreSQL
    participant D as Outbox dispatcher
    participant B as Browser B

    A->>API: Move task, with version
    API->>API: Check membership and role
    API->>DB: Save task and event in one transaction
    alt Version is stale
        API-->>A: 409 Conflict
        A->>API: Fetch current task
    else Saved
        API-->>A: 200 with new version
        D->>DB: Read pending events
        D->>B: Board changed, through SignalR
        D->>DB: Mark event as delivered
    end
```

- **Events are not lost.** The change and its event are committed together, so a crash cannot save one without the other.
- **Events may repeat.** A crash after sending but before marking causes a second delivery. Consumers that store data record handled event IDs and ignore repeats. Browsers ignore versions they already have.
- **Live messages are hints.** A browser can miss messages while disconnected, so it refetches the board after reconnecting. The database is always the source of truth.

### Later: RabbitMQ

In Increment 6 the dispatcher also publishes to RabbitMQ. An event is marked as delivered only after the broker confirms it. Notification handling moves to the worker, with retries and a dead-letter queue for messages that keep failing. Live updates stay in the API, because the browsers are connected there.

### Later: Redis

In Increment 7 Redis holds short-lived presence data and relays SignalR messages between API instances. If Redis is unavailable, presence disappears and viewers on another instance may need to refresh, but no saved data is affected.

## API conventions

- REST endpoints under `/api`, described by OpenAPI. TypeScript types for the web app are generated from that description.
- Errors use the Problem Details format.

| Status | Meaning |
|---|---|
| 400 | Invalid input or missing antiforgery token |
| 401 | Not signed in |
| 403 | Signed in and a member, but the role does not allow it |
| 404 | Does not exist, or the user is not a member |
| 409 | The record changed since it was read, or its state does not allow this, such as an archived project |
| 429 | Too many requests |

## Security

- **Sessions:** ASP.NET Core Identity with an HttpOnly, Secure, SameSite cookie, valid for 14 days and renewed with use. Page scripts cannot read it. The keys that protect it are stored in the database, so sessions survive a deployment.
- **Passwords:** at least 12 characters, with no rules about character types. Every failed sign-in gets the same answer, including for a locked account, so sign-in does not reveal which emails exist. Registration does reveal it, because it must say when an email is taken.
- **Cross-site requests:** state-changing requests need an antiforgery token. The web app replaces a stale token and retries once. The SignalR endpoint accepts connections only from the site's own origin.
- **Authorization:** checked on the server for every request. The web app hides unavailable actions for convenience only.
- **Personal data:** other modules get names and email addresses from Identity through `IUserDirectory`. An email address is shown only to its owner and in the member list of a shared workspace.
- **Live connections:** membership is checked before joining a board's group. When someone is removed from a workspace, their connections leave its groups.
- **Abuse:** sign-in, registration, invitation previews and demo creation are rate limited. Repeated sign-in failures lock an account temporarily.
- **Secrets:** kept in environment files on the server and never committed.

## Testing

| Level | Covers | Tools |
|---|---|---|
| Unit | Business rules with no infrastructure | xUnit, Vitest |
| Integration | Endpoints, permissions and queries against real PostgreSQL | xUnit, Testcontainers |
| Architecture | Module references | xUnit |
| End to end | Main user flows and an accessibility scan in a browser | Playwright, axe |
| Load | NFR-01, before v1.0 | Chosen in Increment 5 |

## Deployment

GitHub Actions tests the code, builds container images and, once a server is configured, deploys them to it. Database migrations run as a separate step before the new version starts, so each migration must also work with the previous version. Caddy provides HTTPS certificates. A nightly database dump is copied off the server.

A single server means a server failure takes the site down. That is acceptable for this project; recovery is by restoring the latest backup to a new server. See [operations.md](operations.md) for instructions.

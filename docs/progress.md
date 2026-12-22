# Progress

Status of every item in [requirements.md](requirements.md). This file is updated in the same pull request as the work it describes.

**Now:** Increment 0, documentation baseline, ready for review.
**Next:** Increment 1, deployed walking skeleton.

Status values: **Planned**, **In progress**, **Done**. An item is Done only when its evidence column links to a test, pull request or recorded check.

## Increments

| # | Outcome | Done when | Status |
|---|---|---|---|
| 0 | Documentation baseline | Requirements, architecture, first decision records and this tracker are merged | In progress |
| 1 | Deployed walking skeleton with sign-in | A visitor can register, sign in and sign out on the live URL; CI is green | Planned |
| 2 | Workspaces, roles and invitations | The roles table is covered by integration tests | Planned |
| 3 | Projects and Kanban board | Tasks can be created, edited, assigned and dragged; conflicts are handled | Planned |
| 4 | Outbox and live updates | Two browsers see each other's changes within 1 second | Planned |
| 5 | Comments, activity and demo mode: **v1.0** | The demo works, the load test meets its targets, the README has screenshots | Planned |
| 6 | RabbitMQ, worker and notifications | Alerts survive a worker restart; password reset by email works | Planned |
| 7 | Redis presence and SignalR backplane | Live updates work across two API instances | Planned |

## Functional requirements

| ID | Requirement | Increment | Status | Evidence |
|---|---|---|---|---|
| FR-01 | Register | 1 | Planned | |
| FR-02 | Sign in and out | 1 | Planned | |
| FR-03 | Password reset | 6 | Planned | |
| FR-04 | Workspaces | 2 | Planned | |
| FR-05 | Invitation links | 2 | Planned | |
| FR-06 | Manage members | 2 | Planned | |
| FR-07 | Enforce roles | 2, extended in 3 and 5 | Planned | |
| FR-08 | Projects | 3 | Planned | |
| FR-09 | Board columns | 3 | Planned | |
| FR-10 | Tasks | 3 | Planned | |
| FR-11 | Move tasks | 3 | Planned | |
| FR-12 | Conflicting edits | 3 | Planned | |
| FR-13 | Board filters | 3 | Planned | |
| FR-14 | Live updates | 4 | Planned | |
| FR-15 | Comments | 5 | Planned | |
| FR-16 | Activity history | 5 | Planned | |
| FR-17 | Demo mode | 5 | Planned | |
| FR-18 | In-app notifications | 6 | Planned | |
| FR-19 | Email notifications | 6 | Planned | |
| FR-20 | Presence | 7 | Planned | |

## Non-functional requirements

| ID | Area | Increment | Status | Evidence |
|---|---|---|---|---|
| NFR-01 | Performance | 5 | Planned | |
| NFR-02 | Real-time | 4 | Planned | |
| NFR-03 | Security | 1 | Planned | |
| NFR-04 | Reliability | 4, extended in 6 | Planned | |
| NFR-05 | Recovery | 1 | Planned | |
| NFR-06 | Accessibility | 5, checked from 1 onward | Planned | |
| NFR-07 | Operability | 1 | Planned | |
| NFR-08 | Maintainability | 1 | Planned | |
| NFR-09 | Setup | 1 | Planned | |

## Changelog

| Date | Change |
|---|---|
| 2026-12-22 | Wrote the documentation baseline and changed the planned backend from Go to .NET |

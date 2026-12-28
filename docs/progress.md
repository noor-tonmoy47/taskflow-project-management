# Progress

Status of every item in [requirements.md](requirements.md). This file is updated in the same pull request as the work it describes.

**Now:** Increment 3 is done. Increment 1 still needs a server.
**Next:** Increment 4: the outbox and live updates.

Left in Increment 1:

- [x] Push to GitHub and get the first green CI run
- [ ] Set up the VPS and domain, then deploy ([instructions](operations.md))
- [ ] Set up the nightly backup and its off-server copy, and restore one of those backups
- [ ] Check logs and traces on the server

Status values: **Planned**, **In progress**, **Done**. An item is Done only when its evidence column links to a test, pull request or recorded check.

Known gap: deleting a workspace leaves its projects in the database. Nobody can reach them, because every request for them gets 404. Increment 4 adds the event that removes them.

## Increments

| # | Outcome | Done when | Status |
|---|---|---|---|
| 0 | Documentation baseline | Requirements, architecture, first decision records and this tracker are merged | Done |
| 1 | Deployed walking skeleton with sign-in | A visitor can register, sign in and sign out on the live URL; CI is green | In progress |
| 2 | Workspaces, roles and invitations | The roles table is covered by integration tests | Done |
| 3 | Projects and Kanban board | Tasks can be created, edited, assigned and dragged; conflicts are handled | Done |
| 4 | Outbox and live updates | Two browsers see each other's changes within 1 second | Planned |
| 5 | Comments, activity and demo mode: **v1.0** | The demo works, the load test meets its targets, the README has screenshots | Planned |
| 6 | RabbitMQ, worker and notifications | Alerts survive a worker restart; password reset by email works | Planned |
| 7 | Redis presence and SignalR backplane | Live updates work across two API instances | Planned |

## Functional requirements

| ID | Requirement | Increment | Status | Evidence |
|---|---|---|---|---|
| FR-01 | Register | 1 | Done | [RegistrationTests](../tests/TaskFlow.IntegrationTests/RegistrationTests.cs), [browser test](../web/e2e/auth.spec.ts) |
| FR-02 | Sign in and out | 1 | Done | [SignInTests](../tests/TaskFlow.IntegrationTests/SignInTests.cs), [browser test](../web/e2e/auth.spec.ts) |
| FR-03 | Password reset | 6 | Planned | |
| FR-04 | Workspaces | 2 | Done | [WorkspaceTests](../tests/TaskFlow.IntegrationTests/WorkspaceTests.cs), [browser test](../web/e2e/workspaces.spec.ts) |
| FR-05 | Invitation links | 2 | Done | [InvitationTests](../tests/TaskFlow.IntegrationTests/InvitationTests.cs), [browser test](../web/e2e/workspaces.spec.ts) |
| FR-06 | Manage members | 2 | Done | [MemberTests](../tests/TaskFlow.IntegrationTests/MemberTests.cs), [browser test](../web/e2e/workspaces.spec.ts) |
| FR-07 | Enforce roles | 2, extended in 3 and 5 | In progress | Workspace rows: [WorkspacePermissionTests](../tests/TaskFlow.IntegrationTests/WorkspacePermissionTests.cs), [RolePolicyTests](../tests/TaskFlow.UnitTests/RolePolicyTests.cs). Project, column and task rows: [ProjectPermissionTests](../tests/TaskFlow.IntegrationTests/ProjectPermissionTests.cs). Comments follow in 5. |
| FR-08 | Projects | 3 | Done | [ProjectTests](../tests/TaskFlow.IntegrationTests/ProjectTests.cs), [browser test](../web/e2e/projects.spec.ts) |
| FR-09 | Board columns | 3 | Done | [ColumnTests](../tests/TaskFlow.IntegrationTests/ColumnTests.cs), [PositionKeyTests](../tests/TaskFlow.UnitTests/PositionKeyTests.cs), [browser test](../web/e2e/projects.spec.ts) |
| FR-10 | Tasks | 3 | Done | [TaskTests](../tests/TaskFlow.IntegrationTests/TaskTests.cs), [browser test](../web/e2e/projects.spec.ts) |
| FR-11 | Move tasks | 3 | Done | [TaskMoveTests](../tests/TaskFlow.IntegrationTests/TaskMoveTests.cs), [browser test](../web/e2e/board.spec.ts) |
| FR-12 | Conflicting edits | 3 | Done | [TaskTests](../tests/TaskFlow.IntegrationTests/TaskTests.cs), [browser test](../web/e2e/projects.spec.ts) |
| FR-13 | Board filters | 3 | Done | [Web tests](../web/src/projects/moving.test.tsx), [browser test](../web/e2e/board.spec.ts) |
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
| NFR-03 | Security | 1 | Done | [RegistrationTests](../tests/TaskFlow.IntegrationTests/RegistrationTests.cs), [SignInTests](../tests/TaskFlow.IntegrationTests/SignInTests.cs), [PlatformTests](../tests/TaskFlow.IntegrationTests/PlatformTests.cs) |
| NFR-04 | Reliability | 4, extended in 6 | Planned | |
| NFR-05 | Recovery | 1 | In progress | Restore rehearsed locally on 2026-12-22. Nightly schedule and off-server copy need the server. |
| NFR-06 | Accessibility | 5, checked from 1 onward | In progress | [Automated scan](../web/e2e/accessibility.spec.ts). Manual check is due in Increment 5. |
| NFR-07 | Operability | 1 | In progress | Health checks: [PlatformTests](../tests/TaskFlow.IntegrationTests/PlatformTests.cs). Logs and traces are to be checked on the server. |
| NFR-08 | Maintainability | 1 | Done | [ModuleBoundaryTests](../tests/TaskFlow.ArchitectureTests/ModuleBoundaryTests.cs). [CI](https://github.com/noor-tonmoy47/taskflow-project-management/actions) passes on `main`. |
| NFR-09 | Setup | 1 | Done | Clean-clone rehearsal on 2026-12-22 |

## Changelog

| Date | Change |
|---|---|
| 2026-12-28 | Added dragging tasks, a form that moves a task without dragging, and board filters |
| 2026-12-28 | Added projects, board columns and tasks, with a warning when two people edit the same task. Decided that anyone who can edit tasks can delete them, and that labels are plain words |
| 2026-12-23 | Added display names, workspaces, roles, invitation links and leaving a workspace. Existing accounts are named after the first part of their email |
| 2026-12-22 | Added accounts, sign-in, the web app shell, CI and deployment scripts. Rehearsed deployment, redeployment, backup and restore locally |
| 2026-12-22 | Wrote the documentation baseline and changed the planned backend from Go to .NET |

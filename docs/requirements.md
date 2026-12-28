# Requirements

This document defines what TaskFlow must do. Delivery status for every requirement is tracked in [progress.md](progress.md).

## Purpose

TaskFlow helps small teams plan and track work on shared boards that stay current without refreshing. As a portfolio project it must also be easy to try and easy to review.

## Users

| User | Needs |
|---|---|
| Team lead | Set up a workspace, invite people, control what they can do |
| Team member | See their work, move it forward, discuss it |
| Stakeholder | Follow progress without changing anything |
| Portfolio visitor | Try the product quickly, without creating an account |

## Scale

- 100 registered users
- About 30 users online at once
- One region and one server

## Roles

Roles apply per workspace.

| Action | Owner | Admin | Member | Viewer |
|---|---|---|---|---|
| View boards, comments and activity | yes | yes | yes | yes |
| Create, edit, move and delete tasks; comment | yes | yes | yes | no |
| Manage projects and columns | yes | yes | no | no |
| Invite and remove Members and Viewers | yes | yes | no | no |
| Rename the workspace | yes | yes | no | no |
| Add, remove or change Admins | yes | no | no | no |
| Delete the workspace | yes | no | no | no |
| Leave the workspace | no | yes | yes | yes |

Each workspace has exactly one Owner, the person who created it. Transferring ownership is out of scope for v1.0.

## Functional requirements

### Accounts

| ID | Requirement | Acceptance criteria |
|---|---|---|
| FR-01 | Register with a name, email and password | The name is what other people see. Creates an account and signs the user in. A weak password is rejected with a reason. An already registered email cannot be registered again. |
| FR-02 | Sign in and out | A wrong email and a wrong password give the same message. Repeated failures lock the account temporarily. After sign-out, the old session no longer works in that browser. |
| FR-03 | Reset a forgotten password by email | The link works once and expires. The response does not reveal whether the email is registered. |

### Workspaces

| ID | Requirement | Acceptance criteria |
|---|---|---|
| FR-04 | Create, rename and delete workspaces | The creator becomes Owner. Deletion asks for confirmation. Non-members receive "not found". |
| FR-05 | Invite people by link | The inviter picks the role. Links expire after 7 days, work once and can be revoked. |
| FR-06 | Manage members | Roles can be changed and members removed within the limits of the roles table. A removed member loses access on their next request. Anyone except the Owner can leave. Email addresses appear only in the member list. |
| FR-07 | Enforce roles | Every cell of the roles table is checked on the server and covered by a test. |

### Projects and tasks

| ID | Requirement | Acceptance criteria |
|---|---|---|
| FR-08 | Manage projects | Create, rename, archive and restore. Archived projects are read-only. |
| FR-09 | Manage board columns | A new project starts with To do, In progress and Done. Columns can be added, renamed and reordered. A column that contains tasks cannot be deleted. |
| FR-10 | Manage tasks | A task has a title, description, assignee, priority, due date and labels. Only the title is required. Assignees must be workspace members. Labels are plain words typed on a task. Deleting a task asks for confirmation and cannot be undone. |
| FR-11 | Move tasks | Tasks can be dragged within and between columns, or moved by keyboard. The order survives a reload. |
| FR-12 | Handle conflicting edits | Saving over a newer version is rejected. The user is told and sees the current version. |
| FR-13 | Filter the board | Filter by assignee, label and text in the title. |

### Collaboration

| ID | Requirement | Acceptance criteria |
|---|---|---|
| FR-14 | Live board updates | A change appears for others viewing the board without a refresh. After a dropped connection the board catches up automatically. |
| FR-15 | Comment on tasks | Authors can edit and delete their own comments. Owners and Admins can delete any comment. |
| FR-16 | Activity history | Each task shows who changed what and when. History cannot be edited. |

### Demo

| ID | Requirement | Acceptance criteria |
|---|---|---|
| FR-17 | Try without an account | One click opens a private workspace with sample data. It is deleted 24 hours after creation. |

### Notifications and presence

| ID | Requirement | Acceptance criteria |
|---|---|---|
| FR-18 | In-app notifications | Users are notified when assigned, mentioned or when a task is due soon. Notifications can be marked as read. |
| FR-19 | Email notifications | The same events can be sent by email. Users can turn each type off. |
| FR-20 | Presence | A board shows who else is viewing it. |

## Non-functional requirements

| ID | Area | Requirement | How it is checked |
|---|---|---|---|
| NFR-01 | Performance | 95% of API requests finish within 300 ms with 30 active users | Load test before v1.0 |
| NFR-02 | Real-time | Changes appear for other viewers within 1 second | End-to-end test with two browsers |
| NFR-03 | Security | Passwords are hashed. Session cookies are HttpOnly and Secure. State-changing requests require an antiforgery token. Sign-in and registration are rate limited. | Integration tests |
| NFR-04 | Reliability | No recorded event is lost if the application restarts. A repeated event has no repeated effect. | Integration tests that stop and restart delivery |
| NFR-05 | Recovery | Database backups run nightly and are stored off the server. At most 24 hours of data can be lost. | Restore rehearsal |
| NFR-06 | Accessibility | Main flows work by keyboard and meet WCAG 2.2 AA contrast | Automated scan and manual check |
| NFR-07 | Operability | Health checks, structured logs and request traces are available | Checked after each deployment |
| NFR-08 | Maintainability | Module boundaries are enforced by tests. Every pull request must pass CI. | Architecture tests and CI |
| NFR-09 | Setup | A new developer can run the project from the README on a machine with Docker, .NET and Node | Clean-clone rehearsal |

## Out of scope

Billing, native mobile apps, Gantt charts, file attachments, single sign-on, microservices and Kubernetes.

## Known limits before email arrives

Until Increment 6 there is no email. Accounts cannot recover a forgotten password, email addresses are not verified, and invitation links must be shared by the inviter.

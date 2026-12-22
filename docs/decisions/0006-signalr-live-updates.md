# 0006: Use SignalR for live updates

Status: Accepted, 2026-12-22. To be implemented in Increment 4.

## Context

People viewing the same board should see changes within one second.

## Options

- **Polling:** simplest, but either slow to update or wasteful.
- **Server-sent events:** fits one-way updates, but grouping by board would be custom work.
- **Raw WebSockets:** full control, but connection handling, grouping and message format must all be written.
- **SignalR:** part of ASP.NET Core, uses WebSockets with fallbacks, and includes groups and automatic reconnection.

## Decision

Use SignalR to tell browsers what changed. All changes are still made through the REST API, so validation and permissions live in one place.

## Consequences

- The browser refetches the board after reconnecting, because it may have missed messages.
- Group membership must be checked when joining and withdrawn when access is removed.
- With more than one API instance, messages must be relayed between them. Redis does this in Increment 7.

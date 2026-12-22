# 0005: Deliver events through a transactional outbox

Status: Accepted, 2026-12-22. To be implemented in Increment 4.

## Context

Saving a task must lead to live updates, activity history and later notifications. Publishing after the save can lose the event if the process stops in between. Publishing before it can announce a change that never happened.

## Options

- **Publish directly after saving:** simple, but events can be lost.
- **Messaging library with an outbox:** MassTransit v9 is a commercial product. Wolverine supports PostgreSQL and RabbitMQ, but it is a large framework that hides the mechanism this project wants to show.
- **Small custom outbox:** the event is stored in the same transaction as the change, and a background dispatcher delivers it.

## Decision

Write a small outbox. Start with delivery inside the API process, then add RabbitMQ using its official client in Increment 6. If the custom code grows beyond storing, dispatching, retrying and cleaning up, move to Wolverine.

## Consequences

- An event is stored if and only if its change is saved.
- Delivery is at least once, so consumers must tolerate repeats.
- Events arrive slightly after the change. The dispatcher is signalled after each save to keep the delay short, with polling as a fallback.
- The project owns this code, including its tests, retries and cleanup.

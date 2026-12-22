# 0002: Structure the system as a modular monolith

Status: Accepted, 2026-12-22

## Context

The system serves about 100 users and is built and operated by one person. It should still show clear boundaries between business areas.

## Options

- **Layered monolith:** simplest to start, but business areas tend to become entangled.
- **Modular monolith:** one deployment, with boundaries between modules enforced by project references and tests.
- **Microservices:** independent scaling and deployment, at the cost of network failures, distributed data and more to operate. Nothing at this scale needs that.

## Decision

Build one API made of modules. A module exposes a `Contracts` project and keeps everything else private. Architecture tests fail the build when a boundary is crossed.

A worker process is added in Increment 6. It runs the same modules and is not a separate service with its own data.

## Consequences

- There is one application to deploy, debug and trace.
- Some code is needed for contracts that a layered design would avoid.
- All modules scale and fail together.
- A module could be extracted later, because others already depend only on its contracts.

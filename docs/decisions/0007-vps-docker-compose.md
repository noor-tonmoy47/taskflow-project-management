# 0007: Host on one VPS with Docker Compose

Status: Accepted, 2026-12-22

## Context

The demo needs an API, a database and later a broker, a cache and a worker, all running continuously at a low and predictable cost.

## Options

- **Free hosting tiers:** no cost, but they usually pause idle services and do not suit this many always-on parts.
- **Azure Container Apps with managed PostgreSQL:** managed scaling and backups, with higher and less predictable cost.
- **Kubernetes:** far more operational work than one small application justifies.
- **One VPS with Docker Compose:** fixed cost and nearly the same setup as local development.

## Decision

Run everything on one Linux VPS with Docker Compose. Caddy handles HTTPS.

## Consequences

- The author is responsible for updates, firewall rules, monitoring and backups.
- The server is a single point of failure. Nightly off-server backups limit data loss to 24 hours.
- Deployments may cause a brief interruption.
- The containers can move to another host later without application changes.

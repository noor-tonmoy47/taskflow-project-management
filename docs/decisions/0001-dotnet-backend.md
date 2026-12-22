# 0001: Build the backend in .NET 10

Status: Accepted, 2026-12-22

## Context

The project was first described as a Go system. No Go code was written. The author is currently more comfortable with .NET, and the goal is to show sound design in a finished product, not to learn a language.

## Options

- **Go:** small binaries and low memory use, but slower progress for this author.
- **.NET 8 or 9:** familiar versions, but both left support on 10 November 2026.
- **.NET 10:** long-term support until November 2028.

## Decision

Use .NET 10 with ASP.NET Core and EF Core.

## Consequences

- Sign-in, real-time connections, health checks and rate limiting come with the framework, so fewer third-party packages are needed.
- Containers use more memory than equivalent Go services, which matters slightly on a small server.
- An upgrade is needed before support ends in November 2028.

# 0003: Use one PostgreSQL database with a schema per module

Status: Accepted, 2026-12-22

## Context

Modules need clear data ownership, but running several databases on one small server adds work without a matching benefit.

## Options

- **One shared schema:** easiest queries, but nothing discourages modules from using each other's tables.
- **One schema per module:** ownership is visible and there is still one database to run and back up.
- **One database per module:** strongest separation, with several connections, migrations and backups to manage.

## Decision

Use one database. Each module has its own schema, EF Core context and migrations. There are no foreign keys between schemas.

## Consequences

- One backup captures a consistent copy of everything.
- The database does not protect references between modules. Modules must handle a referenced record that no longer exists.
- Data shown together from two modules needs two queries or a stored copy, not a join.

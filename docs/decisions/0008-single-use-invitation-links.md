# 0008: Invite people with single-use links

Status: Accepted, 2026-12-23

## Context

Owners and Admins need to bring people into a workspace. There is no email until Increment 6, and the person invited may not have an account yet. Whoever holds an invitation gains access, so a leaked one matters.

## Options

- **Add an existing account by email address:** simple, but the person must register first, and the answer reveals who has an account.
- **One reusable link per workspace:** easy to share, but one leak lets in any number of people, and nobody can tell who was meant to use it.
- **A signed link that is not stored:** needs no table, but it cannot be revoked or limited to one use without storing something anyway.
- **A stored, single-use link:** needs a table and one link per person.

## Decision

Each invitation is a random 256-bit token for one role. It works once, for 7 days, and can be revoked.

- Only a SHA-256 hash of the token is stored, so the link is shown once. A fast hash is enough because the token is random and too long to guess, unlike a password.
- The link is `/invite#<token>`. Browsers do not send the part after `#`, so the token stays out of server logs. The web app sends it in a request body.
- Used, expired, revoked and unknown links all get the same answer.
- Removing or demoting an Admin revokes the unused links they created, so they cannot return with one.

## Consequences

- A lost link cannot be shown again. The inviter cancels it and creates another.
- Inviting ten people takes ten links.
- Anyone who gets an unused link can take the place. The member list shows who joined, and they can be removed.
- Anyone holding a valid link can see the workspace name and the inviter's name before signing in.
- When email arrives, the same links can be sent automatically.

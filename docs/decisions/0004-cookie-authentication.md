# 0004: Authenticate with cookies

Status: Accepted, 2026-12-22

## Context

The only client is a browser app served from the same origin as the API. Live connections must use the same identity as ordinary requests.

## Options

- **Tokens stored by the browser app:** common for separate APIs, but any injected script can read them, and refresh and revocation need extra work.
- **Cookies with ASP.NET Core Identity:** scripts cannot read the session, and SignalR uses it automatically. Requires protection against cross-site requests.
- **External identity provider:** less security code to own, but adds a dependency and sign-up friction for a small demo.

## Decision

Use ASP.NET Core Identity with an HttpOnly, Secure, SameSite cookie. Require antiforgery tokens on state-changing requests.

## Consequences

- The site and API must stay on the same origin.
- The keys that protect cookies must be stored outside the container, or every deployment signs everyone out.
- A future mobile or third-party client would need a token-based option in addition.
